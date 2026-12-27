using Microsoft.AspNetCore.ResponseCompression;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using TheRoundRobin.Api;
using TheRoundRobin.Api.Admin;
using TheRoundRobin.Api.Alerts;
using TheRoundRobin.Api.Auth;
using TheRoundRobin.Api.Templates;

var builder = WebApplication.CreateBuilder(args);

// One MongoDB client, shared by the mobile content store and the administration stores.
builder.Services.AddSingleton<MongoConnection>();
builder.Services.AddSingleton<IContentStore, MongoContentStore>();
builder.Services.AddSingleton<IVendorAdminStore, MongoVendorAdminStore>();
builder.Services.AddSingleton<ILegalDocumentStore, MongoLegalDocumentStore>();
builder.Services.AddSingleton<IAlertAdminStore, MongoAlertAdminStore>();
builder.Services.AddSingleton<IInsightAdminStore, MongoInsightAdminStore>();
builder.Services.AddSingleton<IInsightRevisionStore, MongoInsightRevisionStore>();
builder.Services.AddSingleton<ISettingsStore, MongoSettingsStore>();

// Every animation template the API knows, read from rr_templates. Adding one is a new document
// in that collection: no code here, no deployment, no app release.
builder.Services.AddSingleton<ITemplateSource, MongoTemplateSource>();
builder.Services.AddSingleton<TemplateRegistry>();
builder.Services.AddSingleton<IUserAlertStore, MongoUserAlertStore>();

// Keep property names exactly as they are stored in the database.
// Property names are left exactly as the C# spells them, because the mobile app reads them that
// way. Enums travel as their names ("Security", "Critical"), not as numbers: the mobile endpoints
// return plain dictionaries and carry no enums, so they are unaffected.
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = null;
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// The administration endpoints are behind an API key. The mobile endpoints carry no [Authorize]
// attribute and are unaffected: there is no fallback policy here on purpose.
builder.Services.Configure<ApiKeyOptions>(builder.Configuration.GetSection("ApiKeys"));
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyDefaults.Scheme, _ => { });

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy(ApiKeyDefaults.ReadPolicy, p => p
        .AddAuthenticationSchemes(ApiKeyDefaults.Scheme)
        .RequireAuthenticatedUser()
        .RequireClaim(ApiKeyDefaults.AccessClaim, ApiKeyDefaults.ReadAccess, ApiKeyDefaults.ReadWriteAccess));

    o.AddPolicy(ApiKeyDefaults.WritePolicy, p => p
        .AddAuthenticationSchemes(ApiKeyDefaults.Scheme)
        .RequireAuthenticatedUser()
        .RequireClaim(ApiKeyDefaults.AccessClaim, ApiKeyDefaults.ReadWriteAccess));

    // Only the content-generation key. Note that the administration keys are NOT listed: a
    // content key opens /api/content and nothing else, and an administration key has no business
    // claiming lessons as though it were a generator.
    o.AddPolicy(ApiKeyDefaults.ContentPolicy, p => p
        .AddAuthenticationSchemes(ApiKeyDefaults.Scheme)
        .RequireAuthenticatedUser()
        .RequireClaim(ApiKeyDefaults.AccessClaim, ApiKeyDefaults.ContentAccess));
});

// The phone app is a bundled page with no web origin of its own, so the API accepts reads from anywhere.
// Everything there is read-only public content; nothing personal is served until sign-in exists.
// The administration endpoints are not part of this: they are called server-side, never from a browser.
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().WithMethods("GET").AllowAnyHeader()));

// A lesson now carries the JavaScript that draws it, so responses got much bigger: the renderer
// is the largest thing the app downloads. This code compresses to about a quarter of its size,
// and the phone is often on a poor connection, so it is worth the CPU. HTTPS is enabled here
// because the API will be behind TLS in Cloudflare and the compression would otherwise stop.
builder.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["application/json"]);
});

var app = builder.Build();

app.UseResponseCompression();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/api/health"));

// The container readiness probe. Deliberately trivial and deliberately anonymous: it says
// this process is listening, nothing more. A probe that touched Mongo would keep a
// container out of service for a fault that has nothing to do with whether it can serve.
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();


// The unique index on slug is the real guard against two vendors sharing one.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<IVendorAdminStore>()
        .EnsureIndexesAsync(CancellationToken.None);
    await scope.ServiceProvider.GetRequiredService<IAlertAdminStore>()
        .EnsureIndexesAsync(CancellationToken.None);
    await scope.ServiceProvider.GetRequiredService<IUserAlertStore>()
        .EnsureIndexesAsync(CancellationToken.None);
    await scope.ServiceProvider.GetRequiredService<IInsightAdminStore>()
        .EnsureIndexesAsync(CancellationToken.None);
    await scope.ServiceProvider.GetRequiredService<IInsightRevisionStore>()
        .EnsureIndexesAsync(CancellationToken.None);

    // Any generation job whose claim lapsed while the API was down goes back in the queue.
    await scope.ServiceProvider.GetRequiredService<IInsightAdminStore>()
        .RecoverAbandonedAsync(CancellationToken.None);
}

app.Run();

public partial class Program { }
