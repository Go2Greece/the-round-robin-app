using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

/// <summary>Alerts and news. Everything goes through the administration API.</summary>
[Route("admin/alerts")]
public class AlertsController(AlertApiClient alerts, VendorApiClient vendors) : Controller
{
    // GET /admin/alerts
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] AlertFilter filter, CancellationToken ct)
    {
        var page = await alerts.ListAsync(filter, ct);
        if (!page.Ok) TempData["Error"] = page.Message;

        return View(new AlertListViewModel
        {
            Results = page.Value ?? new AlertPage { Page = filter.Page },
            Filter = filter,
            Vendors = await CatalogueAsync(ct)
        });
    }

    // GET /admin/alerts/create
    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken ct) =>
        View("Form", new AlertForm
        {
            Catalogue = await CatalogueAsync(ct),
            Facts = [new AlertFact()],
            Sections = [new AlertSection { Title = "Summary" }],
            PublishedAt = DateTime.UtcNow
        });

    // POST /admin/alerts/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AlertForm form, CancellationToken ct)
    {
        Tidy(form);
        if (!ModelState.IsValid || !await AudienceIsRealAsync(form, ct))
            return await Redisplay(form, ct);

        var result = await alerts.CreateAsync(form, ct);
        if (result.Ok)
        {
            TempData["Success"] = $"\"{result.Value!.Title}\" was saved as {Word(result.Value.Status)}.";
            return RedirectToAction(nameof(Edit), new { id = result.Value.Id });
        }

        Explain(result);
        return await Redisplay(form, ct);
    }

    // GET /admin/alerts/{id}/edit
    [HttpGet("{id}/edit")]
    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        var result = await alerts.GetAsync(id, ct);
        if (!result.Ok || result.Value is null)
        {
            TempData["Error"] = result.NotFound ? "That alert no longer exists." : result.Message;
            return RedirectToAction(nameof(Index));
        }

        var form = AlertForm.From(result.Value);
        form.Catalogue = await CatalogueAsync(ct);
        if (form.Facts.Count == 0) form.Facts.Add(new AlertFact());
        if (form.Sections.Count == 0) form.Sections.Add(new AlertSection());
        return View("Form", form);
    }

    // POST /admin/alerts/{id}/edit
    [HttpPost("{id}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, AlertForm form, CancellationToken ct)
    {
        form.Id = id;
        Tidy(form);
        if (!ModelState.IsValid || !await AudienceIsRealAsync(form, ct))
            return await Redisplay(form, ct);

        var result = await alerts.UpdateAsync(id, form, ct);
        if (result.Ok)
        {
            TempData["Success"] = $"\"{result.Value!.Title}\" was saved as {Word(result.Value.Status)}.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        if (result.NotFound)
        {
            TempData["Error"] = "That alert no longer exists.";
            return RedirectToAction(nameof(Index));
        }

        Explain(result);
        return await Redisplay(form, ct);
    }

    // POST /admin/alerts/{id}/withdraw
    [HttpPost("{id}/withdraw")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(string id, CancellationToken ct)
    {
        var current = await alerts.GetAsync(id, ct);
        if (!current.Ok || current.Value is null)
        {
            TempData["Error"] = current.NotFound ? "That alert no longer exists." : current.Message;
            return RedirectToAction(nameof(Index));
        }

        var form = AlertForm.From(current.Value);
        form.Action = "withdraw";

        var result = await alerts.UpdateAsync(id, form, ct);
        TempData[result.Ok ? "Success" : "Error"] = result.Ok
            ? $"\"{current.Value.Title}\" was withdrawn. Subscribers will no longer see it."
            : result.Message;

        return RedirectToAction(nameof(Index));
    }

    // POST /admin/alerts/{id}/delete — drafts only; the API refuses anything else.
    [HttpPost("{id}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, string? title, CancellationToken ct)
    {
        var result = await alerts.DeleteAsync(id, ct);
        if (result.Ok)
        {
            TempData["Success"] = $"\"{title}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = result.NotFound ? "That alert no longer exists." : result.Message;
        return result.NotFound
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Edit), new { id });
    }

    /// <summary>The vendor catalogue for the targeting checkboxes and the vendor filter.</summary>
    /// <summary>
    /// The chosen organisation has to be one we actually offer. The catalogue is not posted with
    /// the form, so this cannot live in the model's own validation; it runs here, where the
    /// catalogue is fetched, before anything is saved.
    /// </summary>
    private async Task<bool> AudienceIsRealAsync(AlertForm form, CancellationToken ct)
    {
        // The catalogue is not posted back, so it is restored here before anything reads it. The
        // organisation label the app displays is derived from it: without this the vendor's slug
        // would be stored where its name belongs.
        form.Catalogue = await CatalogueAsync(ct);

        if (form.Audience == AlertForm.AllAudience) return true;
        if (form.Audience == AlertForm.KeepAudience && form.HasMultiVendorTargeting) return true;
        if (form.Catalogue.Any(v => v.Slug == form.Audience)) return true;

        ModelState.AddModelError(nameof(AlertForm.Audience),
            "Choose All, or one of the vendors in the catalogue.");
        return false;
    }

    private async Task<List<Vendor>> CatalogueAsync(CancellationToken ct)
    {
        var result = await vendors.ListAsync(ct);
        return (result.Value ?? []).OrderBy(v => v.SortOrder).ThenBy(v => v.Name).ToList();
    }

    private async Task<IActionResult> Redisplay(AlertForm form, CancellationToken ct)
    {
        form.Catalogue = await CatalogueAsync(ct);
        if (form.Facts.Count == 0) form.Facts.Add(new AlertFact());
        if (form.Sections.Count == 0) form.Sections.Add(new AlertSection());
        return View("Form", form);
    }

    /// <summary>Drops the blank repeating rows the form always carries one of.</summary>
    private void Tidy(AlertForm form)
    {
        form.Facts = form.Facts
            .Where(f => !string.IsNullOrWhiteSpace(f.Label) || !string.IsNullOrWhiteSpace(f.Value)).ToList();
        form.Sections = form.Sections.Where(s => !string.IsNullOrWhiteSpace(s.Title)).ToList();
        form.Vendors = form.Vendors.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().ToList();
        if (form.AllVendors) form.Vendors.Clear();

        // Those rows were bound and validated as part of the model; drop their now-stale entries.
        foreach (var key in ModelState.Keys.Where(k => k.StartsWith("Facts[") || k.StartsWith("Sections[")).ToList())
            ModelState.Remove(key);

        ModelState.Remove(nameof(AlertForm.Catalogue));
        ModelState.Clear();
        TryValidateModel(form);
    }

    private void Explain<T>(ApiResult<T> result)
    {
        foreach (var (field, messages) in result.FieldErrors)
            foreach (var message in messages)
                ModelState.AddModelError(Local(field), message);

        if (result.FieldErrors.Count == 0 && !string.IsNullOrWhiteSpace(result.Message))
            ModelState.AddModelError(string.Empty, result.Message);
    }

    private static string Local(string apiField) => apiField switch
    {
        "" or "$" => string.Empty,
        "Detail" => nameof(AlertForm.Sections),
        _ => char.ToUpperInvariant(apiField[0]) + apiField[1..]
    };

    private static string Word(AlertStatus status) => status switch
    {
        AlertStatus.Published => "published",
        AlertStatus.Scheduled => "scheduled",
        AlertStatus.Withdrawn => "withdrawn",
        _ => "a draft"
    };
}
