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

    [HttpGet("{name}/edit")]
    public async Task<IActionResult> Edit(string name, CancellationToken ct)
    {
        var result = await templates.GetAsync(name, ct);
        if (!result.Ok || result.Value is null)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        var t = result.Value;
        return View(new TemplateEditForm
        {
            Name = t.Name,
            Status = t.Status,
            Version = t.Version,
            Summary = t.Summary,
            Renderer = t.Renderer,
            Css = t.Css,
            // Pretty-printed, because this is edited by a person in a textarea and a single
            // line of minified JSON is not editable by anyone.
            SchemaJson = Pretty(t.Schema),
            RulesJson = Pretty(t.Rules)
        });
    }

    [HttpPost("{name}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string name, TemplateEditForm form, CancellationToken ct)
    {
        form.Name = name;
        if (!ModelState.IsValid) return View(form);

        // The two JSON boxes are parsed here rather than posted blind, so a typo comes back as
        // "the schema is not valid JSON" against the box that holds it, not as a 400 from the
        // API with no idea which field was wrong.
        System.Text.Json.Nodes.JsonNode? schema, rules;
        try { schema = System.Text.Json.Nodes.JsonNode.Parse(form.SchemaJson); }
        catch (Exception e) { ModelState.AddModelError(nameof(form.SchemaJson), "Not valid JSON: " + e.Message); return View(form); }
        try { rules = System.Text.Json.Nodes.JsonNode.Parse(string.IsNullOrWhiteSpace(form.RulesJson) ? "[]" : form.RulesJson); }
        catch (Exception e) { ModelState.AddModelError(nameof(form.RulesJson), "Not valid JSON: " + e.Message); return View(form); }

        var result = await templates.SaveAsync(name, new
        {
            name,
            summary = form.Summary,
            renderer = form.Renderer,
            css = form.Css,
            schema,
            rules
        }, ct);

        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "The save was refused.");
            return View(form);
        }

        TempData["Success"] = $"\"{name}\" saved." +
            (form.IsDraft ? "" : " It is published, so every lesson using it draws the new way from now on.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Indented JSON for a textarea. Bad JSON is returned as-is so it can be repaired.</summary>
    private static string Pretty(System.Text.Json.Nodes.JsonNode? node)
    {
        if (node is null) return "";
        try { return node.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }); }
        catch (Exception) { return node.ToString(); }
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
