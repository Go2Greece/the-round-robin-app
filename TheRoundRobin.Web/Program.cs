using Microsoft.AspNetCore.HttpOverrides;
using TheRoundRobin.Web.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// The lesson pages read the same mobile endpoint the app reads, so there is one copy of the
// content and the page can never say something the app does not.
builder.Services.AddHttpClient("api");
// Price, vendors and contact details live in appsettings.json under "Site", so they change in one place.
builder.Services.Configure<SiteSettings>(builder.Configuration.GetSection("Site"));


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
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

// The container readiness probe. Deliberately trivial and deliberately anonymous: it says
// this process is listening, nothing more. A probe that touched Mongo would keep a
// container out of service for a fault that has nothing to do with whether it can serve.
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();


app.Run();
