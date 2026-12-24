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

app.Run();
