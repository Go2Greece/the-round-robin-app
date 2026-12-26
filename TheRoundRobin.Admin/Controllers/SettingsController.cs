using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

/// <summary>
/// The administration settings. Over the API like every other module here; this project never
/// opens a database connection.
/// </summary>
[Authorize]
[Route("admin/settings")]
public sealed class SettingsController(SettingsApiClient settings) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await settings.GetAsync(ct);
        if (!result.Ok || result.Value is null)
        {
            TempData["Error"] = result.Message;
            return View(new SettingsForm());
        }

        return View(SettingsForm.From(result.Value));
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SettingsForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(form);

        var result = await settings.SaveAsync(form, ct);
        if (!result.Ok || result.Value is null)
        {
            TempData["Error"] = result.Message;
            return View(form);
        }

        TempData["Success"] = "Settings saved. They apply the next time each page loads.";
        return RedirectToAction(nameof(Index));
    }
}
