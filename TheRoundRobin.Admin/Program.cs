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

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/");

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
