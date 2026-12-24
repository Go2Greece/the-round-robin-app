using TheRoundRobin.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IContentStore, MongoContentStore>();

// The phone app is a bundled page with no web origin of its own, so the API accepts reads from anywhere.
// Everything here is read-only public content; nothing personal is served until sign-in exists.
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().WithMethods("GET").AllowAnyHeader()));

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.PropertyNamingPolicy = null);

var app = builder.Build();
app.UseCors();

var api = app.MapGroup("/api");

api.MapGet("/health", async (IServiceProvider services, CancellationToken ct) =>
{
    try
    {
        await services.GetRequiredService<IContentStore>().PingAsync(ct);
        return Results.Ok(new { status = "ok", database = "connected" });
    }
    catch (Exception ex)
    {
        // Message only: an exception from the driver never contains the password, but keep the reply short anyway.
        return Results.Json(new { status = "error", database = "not connected", reason = ex.Message }, statusCode: 503);
    }
});

api.MapGet("/vendors", (IContentStore store, CancellationToken ct) => store.GetVendorsAsync(ct));

api.MapGet("/insights", (string? vendor, int? limit, IContentStore store, CancellationToken ct) =>
    store.GetInsightListAsync(Clean(vendor), Math.Clamp(limit ?? 100, 1, 500), ct));

api.MapGet("/insights/today", async (string? vendor, IContentStore store, CancellationToken ct) =>
{
    var v = Clean(vendor);
    if (v is null) return Results.BadRequest(new { error = "vendor is required, for example /api/insights/today?vendor=f5" });
    var doc = await store.GetTodayInsightAsync(v, DateTime.UtcNow, ct);
    return doc is null ? Results.NotFound(new { error = "no published insight for this vendor" }) : Results.Ok(doc);
});

api.MapGet("/insights/{slug}", async (string slug, IContentStore store, CancellationToken ct) =>
{
    var s = Clean(slug);
    var doc = s is null ? null : await store.GetInsightAsync(s, ct);
    return doc is null ? Results.NotFound(new { error = "insight not found" }) : Results.Ok(doc);
});

api.MapGet("/alerts", (string? type, int? limit, IContentStore store, CancellationToken ct) =>
    store.GetAlertListAsync(Clean(type), Math.Clamp(limit ?? 50, 1, 200), ct));

api.MapGet("/alerts/{slug}", async (string slug, IContentStore store, CancellationToken ct) =>
{
    var s = Clean(slug);
    var doc = s is null ? null : await store.GetAlertAsync(s, ct);
    return doc is null ? Results.NotFound(new { error = "alert not found" }) : Results.Ok(doc);
});

app.MapGet("/", () => Results.Redirect("/api/health"));

app.Run();

// Slugs, vendor ids and alert types are short lower-case words with hyphens. Anything else is treated as absent.
static string? Clean(string? value)
{
    if (string.IsNullOrWhiteSpace(value)) return null;
    value = value.Trim().ToLowerInvariant();
    return value.Length <= 80 && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_') ? value : null;
}

public partial class Program { }
