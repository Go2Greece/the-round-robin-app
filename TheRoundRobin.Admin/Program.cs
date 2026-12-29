using Microsoft.AspNetCore.HttpOverrides;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

// "dotnet run -- hash <password>" prints a hash to put in configuration, then exits.
if (args is ["hash", var plain, ..])
{
    Console.WriteLine(AdminPasswordService.Hash(plain));
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
// Where the admin site finds the API, and who it says it is. Set under "Admin".
builder.Services.Configure<AdminSettings>(builder.Configuration.GetSection("Admin"));
// The administrator password hash and the session rules. Set under "AdminAuthentication".
builder.Services.Configure<AdminAuthenticationOptions>(builder.Configuration.GetSection("AdminAuthentication"));
builder.Services.AddSingleton<AdminPasswordService>();

// How the admin site reaches the API. Keys are sent from the server only: two named clients, one
// carrying the read-only key for GET and one the read-write key for POST, PUT and DELETE.
builder.Services.Configure<AdminApiOptions>(builder.Configuration.GetSection("AdminApi"));
var apiOptions = builder.Configuration.GetSection("AdminApi").Get<AdminApiOptions>() ?? new AdminApiOptions();

void UseApi(HttpClient client, string key)
{
    if (!string.IsNullOrWhiteSpace(apiOptions.BaseAddress))
        client.BaseAddress = new Uri(apiOptions.BaseAddress.TrimEnd('/') + "/");

    client.Timeout = TimeSpan.FromSeconds(Math.Clamp(apiOptions.TimeoutSeconds, 1, 120));

    // An unset key is left off entirely, so the client can say so rather than send an empty header.
    if (!string.IsNullOrWhiteSpace(key))
        client.DefaultRequestHeaders.Add(AdminApiOptions.HeaderName, key);
}

// No ConfigurePrimaryHttpMessageHandler here, and that is deliberate rather than an omission.
// I added AutomaticDecompression to both clients on a hunch that an undecompressed gzip body
// was behind "the API answered with something unexpected". I could not prove it, said so, and
// shipped it anyway. The next thing that happened was the Templates list coming back empty
// through the same client, which had worked before the change. Enabling decompression makes
// the client send Accept-Encoding, which changes what Cloudflare does to the response, so the
// change is the prime suspect for a failure it was supposed to prevent. Reverted until there
// is evidence rather than a theory. The real lesson is below, in the view: a reply that cannot
// be read must never be rendered as "there is nothing here".
builder.Services.AddHttpClient(AdminApiOptions.ReadClient, c => UseApi(c, apiOptions.ReadOnlyKey));
builder.Services.AddHttpClient(AdminApiOptions.WriteClient, c => UseApi(c, apiOptions.ReadWriteKey));

builder.Services.AddScoped<AdminApiClient>();
builder.Services.AddScoped<VendorApiClient>();
builder.Services.AddScoped<ProductApiClient>();
builder.Services.AddScoped<RoleApiClient>();
builder.Services.AddScoped<LegalDocumentApiClient>();
builder.Services.AddScoped<SettingsApiClient>();
builder.Services.AddScoped<TemplateAdminApiClient>();
// The preview draws with whatever rr_templates holds, so it needs the template list too.
builder.Services.AddScoped<TemplateApiClient>();
builder.Services.AddScoped<AlertApiClient>();
builder.Services.AddScoped<InsightApiClient>();

var auth = builder.Configuration.GetSection("AdminAuthentication").Get<AdminAuthenticationOptions>()
           ?? new AdminAuthenticationOptions();

// One administrator, held in a cookie. No user store, no roles, no Identity database.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.LogoutPath = "/Account/Logout";
        o.AccessDeniedPath = "/Account/Login";
        o.ReturnUrlParameter = "returnUrl";
        o.ExpireTimeSpan = auth.SessionLength;   // eight hours by default
        o.SlidingExpiration = true;              // and it renews while the administrator is working
        o.Cookie.Name = "rr_admin";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

// Every page needs a signed-in administrator unless it says [AllowAnonymous].
builder.Services.AddAuthorization(o =>
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Slow down password guessing: a handful of tries per address, then the door shuts for a while.
builder.Services.AddRateLimiter(o =>
{
    o.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = auth.MaxAttempts,
            Window = auth.AttemptWindow,
            QueueLimit = 0
        }));

    o.OnRejected = async (context, token) =>
    {
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait)
            ? (int)Math.Ceiling(wait.TotalSeconds)
            : (int)auth.AttemptWindow.TotalSeconds;

        context.HttpContext.Response.Headers.RetryAfter =
            retryAfter.ToString(CultureInfo.InvariantCulture);

        context.HttpContext.Response.Redirect($"/Account/Login?tooMany=1&retryAfter={retryAfter}");
        await Task.CompletedTask;
    };
});


// Behind the Cloudflare Worker the request arrives with its host rewritten to "container",
// which is how it is addressed to this container. Without this, ASP.NET Core takes that as the
// site's real address and builds absolute URLs from it, so a redirect to the sign-in page came
// back as http://container/Account/Login and the browser could not follow it. The Worker sends
// the real host and scheme as X-Forwarded-Host and X-Forwarded-Proto; this reads them back.
//
// KnownNetworks and KnownProxies are cleared because the hop in front is the Durable Object,
// not an address this process can name. Nothing else can reach the container: it has no route
// of its own and the Worker is the only way in.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/");

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

// The container readiness probe. Deliberately trivial and deliberately anonymous: it says
// this process is listening, nothing more. A probe that touched Mongo would keep a
// container out of service for a fault that has nothing to do with whether it can serve.
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();


app.Run();
