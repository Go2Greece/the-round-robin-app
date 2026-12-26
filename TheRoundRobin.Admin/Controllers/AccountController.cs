using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

[AllowAnonymous]
public class AccountController(AdminPasswordService passwords) : Controller
{
    // GET /Account/Login
    [HttpGet]
    public IActionResult Login(string? returnUrl = null, int? tooMany = null, int? retryAfter = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;

        if (tooMany == 1)
        {
            var minutes = Math.Max(1, (int)Math.Ceiling((retryAfter ?? 300) / 60.0));
            ModelState.AddModelError(string.Empty,
                $"Too many attempts. Try again in about {minutes} minute{(minutes == 1 ? "" : "s")}.");
        }
        else if (!passwords.IsConfigured)
        {
            ModelState.AddModelError(string.Empty,
                "No administrator password is configured. Set AdminAuthentication:PasswordHash in User Secrets.");
        }

        return View(new LoginInput());
    }

    // POST /Account/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginInput input, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid) return View(input);

        if (!passwords.IsConfigured)
        {
            ModelState.AddModelError(string.Empty,
                "No administrator password is configured. Set AdminAuthentication:PasswordHash in User Secrets.");
            return View(input);
        }

        if (!passwords.Verify(input.Password))
        {
            ModelState.AddModelError(string.Empty, "That password is not correct.");
            return View(input);
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "Administrator")],
            CookieAuthenticationDefaults.AuthenticationScheme);

        // Persistent, so the eight hours survive closing the browser; it slides while in use.
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });

        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index", "Home");
    }

    // POST /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }
}
