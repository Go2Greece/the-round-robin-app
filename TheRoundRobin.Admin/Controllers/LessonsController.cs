using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

/// <summary>
/// Lessons: the list, the editor and the editorial actions. Everything goes through the API; this
/// project never opens a database connection.
/// </summary>
[Route("admin/lessons")]
public class LessonsController(
    InsightApiClient insights, VendorApiClient vendors, SettingsApiClient settings,
    ILogger<LessonsController> log) : Controller
{
    /// <summary>
    /// How many lessons a page shows, as configured in Settings. Read per request, so a change
    /// takes effect on the next page load without restarting anything. If the settings cannot be
    /// read the built-in default is used rather than failing the page.
    /// </summary>
    private async Task<int> PageSizeAsync(CancellationToken ct)
    {
        var result = await settings.GetAsync(ct);
        return result.Value?.LessonsPageSize ?? AdministrationSettings.Defaults.LessonsPageSize;
    }

    // GET /admin/lessons
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] InsightFilter filter, CancellationToken ct)
    {
        var model = new InsightListViewModel { Filter = filter };

        var page = await insights.ListAsync(filter, await PageSizeAsync(ct), ct);
        if (page.Ok && page.Value is not null) model.Page = page.Value;
        else model.Error = page.Message;

        await FillPickersAsync(model, ct);
        return View(model);
    }

    // GET /admin/lessons/create
    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken ct) =>
        View("Editor", await EditorAsync(new InsightForm(), "general", ct));

    // POST /admin/lessons/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InsightForm form, CancellationToken ct)
    {
        Tidy(form);
        if (!ModelState.IsValid) return View("Editor", await EditorAsync(form, TabForErrors(), ct));

        var result = await insights.CreateAsync(form.ToRequest(), ct);
        if (result.Ok && result.Value is not null)
        {
            TempData["Success"] = $"\"{result.Value.Title}\" was created.";
            return RedirectToAction(nameof(Edit), new { id = result.Value.Id });
        }

        Explain(result, form);
        return View("Editor", await EditorAsync(form, TabForErrors(), ct));
    }

    // GET /admin/lessons/{id}/edit
    [HttpGet("{id}/edit")]
    public async Task<IActionResult> Edit(string id, [FromQuery] string? tab, CancellationToken ct)
    {
        var result = await insights.GetAsync(id, ct);
        if (!result.Ok || result.Value is null)
        {
            TempData["Error"] = result.Message ?? "That lesson could not be loaded.";
            return RedirectToAction(nameof(Index));
        }

        return View("Editor", await EditorAsync(InsightForm.From(result.Value), tab ?? "general", ct, id));
    }

    // POST /admin/lessons/{id}/edit
    [HttpPost("{id}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, InsightForm form, CancellationToken ct)
    {
        form.Id = id;
        Tidy(form);
        if (!ModelState.IsValid) return View("Editor", await EditorAsync(form, TabForErrors(), ct, id));

        var result = await insights.UpdateAsync(id, form.ToRequest(), ct);
        if (result.Ok && result.Value is not null)
        {
            TempData["Success"] = "Saved.";
            return RedirectToAction(nameof(Edit), new { id, tab = Request.Form["tab"].ToString() });
        }

        Explain(result, form);
        return View("Editor", await EditorAsync(form, TabForErrors(), ct, id));
    }

    /// <summary>
    /// Every workflow move. One action rather than nine near-identical ones, because the API and
    /// the state machine decide what is allowed; this only passes it along.
    /// </summary>
    // POST /admin/lessons/{id}/action
    [HttpPost("{id}/action")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Action(
        string id, string move, int version,
        DateTime? publishDate, string? revisionInstructions, CancellationToken ct)
    {
        string[] allowed =
            ["submit", "approve", "request-changes", "schedule", "publish",
             "withdraw", "retry", "duplicate", "revert-to-draft"];

        if (!allowed.Contains(move))
        {
            TempData["Error"] = "That is not an action this site offers.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        var result = await insights.ActionAsync(id, move,
            new { Version = version, PublishDate = publishDate, RevisionInstructions = revisionInstructions }, ct);

        if (result.Ok && result.Value is not null)
        {
            if (move == "duplicate")
            {
                TempData["Success"] = "Copied. This is the copy; the original is untouched.";
                return RedirectToAction(nameof(Edit), new { id = result.Value.Id });
            }

            TempData["Success"] = $"{Said(move)} \u2014 now {LessonStatusText.Label(result.Value.Status)}.";
            return RedirectToAction(nameof(Edit), new { id, tab = "publishing" });
        }

        log.LogInformation("Lesson action {Move} on {Id} refused: {Message}", move, id, result.Message);
        TempData["Error"] = result.Message ?? "That action was refused.";
        return RedirectToAction(nameof(Edit), new { id, tab = "publishing" });
    }

    // POST /admin/lessons/{id}/delete
    [HttpPost("{id}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var result = await insights.DeleteAsync(id, ct);
        if (result.Ok) TempData["Success"] = "The draft was deleted.";
        else TempData["Error"] = result.Message ?? "That lesson could not be deleted.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Checks animation content without saving, so the administrator can fix it before submitting.
    /// Goes to the API, because the API's schemas are derived from the renderer the app runs; a
    /// second copy of those rules here would drift.
    /// </summary>
    // POST /admin/lessons/validate
    [HttpPost("validate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Validate([FromBody] ValidateRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Template))
            return Json(new { valid = false, problems = new[] { new { path = "template", message = "Choose a template." } } });

        var result = await insights.ValidateAsync(request.Template, request.Content, ct);

        if (!result.Ok || result.Value is null)
            return Json(new
            {
                valid = false,
                problems = new[] { new { path = "", message = result.Message ?? "The check could not be run." } }
            });

        return Json(new
        {
            valid = result.Value.Valid,
            problems = result.Value.Problems.Select(p => new { path = p.Path, message = p.Message })
        });
    }

    public sealed record ValidateRequest(string Template, System.Text.Json.Nodes.JsonNode? Content);

    // ---------------------------------------------------------------------------

    private static string Said(string move) => move switch
    {
        "submit" => "Submitted for generation",
        "approve" => "Approved",
        "request-changes" => "Changes requested",
        "schedule" => "Scheduled",
        "publish" => "Published",
        "withdraw" => "Withdrawn",
        "retry" => "Back in the generation queue",
        "revert-to-draft" => "Returned to draft",
        _ => "Done"
    };

    /// <summary>Opens the tab the first error is on, so the administrator can see what is wrong.</summary>
    private string TabForErrors()
    {
        var bad = ModelState.Where(x => x.Value?.Errors.Count > 0).Select(x => x.Key).ToList();
        if (bad.Any(k => k.Contains("ContentJson") || k.Contains("Content"))) return "animation";
        if (bad.Any(k => k.Contains("Body") || k.Contains("Further"))) return "content";
        if (bad.Any(k => k.Contains("PublishDate"))) return "publishing";
        return "general";
    }

    /// <summary>Drops blank paragraphs the editor may leave behind, then revalidates.</summary>
    private void Tidy(InsightForm form)
    {
        form.Body = [.. form.Body.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim())];
        ModelState.Clear();
        TryValidateModel(form);
    }

    private async Task<InsightEditorViewModel> EditorAsync(
        InsightForm form, string tab, CancellationToken ct, string? id = null)
    {
        var model = new InsightEditorViewModel { Form = form, Tab = tab };

        var catalogue = await vendors.ListAsync(ct);
        model.Vendors = (catalogue.Value ?? []).Where(v => v.Active)
            .OrderBy(v => v.SortOrder).ThenBy(v => v.Name).ToList();

        var templates = await insights.TemplatesAsync(ct);
        model.Templates = templates.Value ?? [];

        if (id is not null)
        {
            var revisions = await insights.RevisionsAsync(id, ct);
            model.Revisions = revisions.Value ?? [];
        }

        return model;
    }

    private async Task FillPickersAsync(InsightListViewModel model, CancellationToken ct)
    {
        var catalogue = await vendors.ListAsync(ct);
        model.Vendors = (catalogue.Value ?? []).OrderBy(v => v.SortOrder).ThenBy(v => v.Name).ToList();

        var statuses = await insights.StatusesAsync(ct);
        model.Statuses = statuses.Value ?? [];

        // The products actually in use, so the filter offers real values rather than free text.
        model.Products = [.. model.Page.Items.Select(i => i.Product)
            .Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().Order()];
    }

    /// <summary>Puts the API's field errors back on the form where they belong.</summary>
    private void Explain<T>(ApiResult<T> result, InsightForm form)
    {
        if (result.FieldErrors is { Count: > 0 })
        {
            foreach (var (field, messages) in result.FieldErrors)
            {
                var key = field switch
                {
                    "Content" => nameof(InsightForm.ContentJson),
                    "Further" => nameof(InsightForm.FurtherUrl),
                    _ => field
                };
                foreach (var m in messages) ModelState.AddModelError(key, m);
            }
            return;
        }

        ModelState.AddModelError(string.Empty, result.Message ?? "The API refused that change.");
    }
}
