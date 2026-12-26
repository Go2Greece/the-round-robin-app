using TheRoundRobin.Admin.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
// Where the admin site finds the API, and who it says it is. Set in appsettings.json under "Admin".
builder.Services.Configure<AdminSettings>(builder.Configuration.GetSection("Admin"));

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/");

app.UseStaticFiles();
app.UseRouting();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
