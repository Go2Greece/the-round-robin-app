using TheRoundRobin.Web.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
// Price, vendors and contact details live in appsettings.json under "Site", so they change in one place.
builder.Services.Configure<SiteSettings>(builder.Configuration.GetSection("Site"));

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/");

app.UseStaticFiles();
app.UseRouting();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

// The container readiness probe. Deliberately trivial and deliberately anonymous: it says
// this process is listening, nothing more. A probe that touched Mongo would keep a
// container out of service for a fault that has nothing to do with whether it can serve.
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();


app.Run();
