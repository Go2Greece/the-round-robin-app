using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

/// <summary>
/// The templates module, and the only place a template is published.
///
/// <para>
/// It exists because Claude can now write a template over the MCP, and writing one must not be
/// the same act as letting the app run it. A template is the JavaScript every phone downloads
/// and executes, so the generator writes a draft and a person here decides. Without this page
/// there was a lock and no key.
/// </para>
/// </summary>
[Authorize]
[Route("admin/templates")]
public sealed class TemplatesController(TemplateAdminApiClient templates) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await templates.ListAsync(ct);
        if (!result.Ok || result.Value is null)
        {
            // Not View(empty list). An empty list renders as "No templates", which is a
            // statement about the database, and the database is not what failed. Graham saw
            // that exact screen while all five templates sat in Atlas untouched. A call that
            // did not come back must look like a failure, never like an answer.
            ViewData["LoadFailed"] = result.Message;
            return View((List<TemplateSummary>?)null);
        }

        return View(result.Value);
    }

    [HttpGet("{name}")]
    public async Task<IActionResult> Details(string name, CancellationToken ct)
    {
        var result = await templates.GetAsync(name, ct);
        if (!result.Ok || result.Value is null)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }

    [HttpPost("{name}/publish")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(string name, CancellationToken ct)
    {
        var result = await templates.PublishAsync(name, ct);
        if (!result.Ok) TempData["Error"] = result.Message;
        else TempData["Success"] = $"\"{name}\" is published. Lessons can use it and the app will draw it.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{name}/withdraw")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(string name, CancellationToken ct)
    {
        var result = await templates.WithdrawAsync(name, ct);
        if (!result.Ok) TempData["Error"] = result.Message;
        else TempData["Success"] = $"\"{name}\" is back to draft. The app will no longer be sent it.";
        return RedirectToAction(nameof(Index));
    }
}
