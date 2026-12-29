using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

/// <summary>
/// Legal documents: list and edit. No create and no delete, by design. Everything goes through
/// the administration API.
/// </summary>
[Route("admin/legal-documents")]
public class LegalDocumentsController(LegalDocumentApiClient documents) : Controller
{
    // GET /admin/legal-documents
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await documents.ListAsync(ct);
        if (!result.Ok || result.Value is null)
        {
            // Not View([]). An empty list renders as "nothing is stored", which is a statement
            // about the database, and the database is not what failed. The page said "nothing
            // is stored, or the API could not be reached" because it genuinely did not know
            // which; it knows here, so it can say.
            ViewData["LoadFailed"] = result.Message ?? "The legal documents could not be read.";
            return View((List<LegalDocument>?)null);
        }

        return View(result.Value);
    }

    // GET /admin/legal-documents/{id}/edit
    [HttpGet("{id}/edit")]
    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        var result = await documents.GetAsync(id, ct);
        if (result.Ok && result.Value is not null) return View(LegalDocumentForm.From(result.Value));

        TempData["Error"] = result.NotFound ? "That document no longer exists." : result.Message;
        return RedirectToAction(nameof(Index));
    }

    // POST /admin/legal-documents/{id}/edit
    [HttpPost("{id}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, LegalDocumentForm form, CancellationToken ct)
    {
        form.Id = id;
        if (!ModelState.IsValid) return View(form);

        var result = await documents.UpdateAsync(id, form, ct);
        if (result.Ok)
        {
            TempData["Success"] = $"\"{result.Value!.Title}\" was saved.";
            return RedirectToAction(nameof(Index));
        }

        if (result.NotFound)
        {
            TempData["Error"] = "That document no longer exists.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var (field, messages) in result.FieldErrors)
            foreach (var message in messages)
                ModelState.AddModelError(Local(field), message);

        if (result.FieldErrors.Count == 0 && !string.IsNullOrWhiteSpace(result.Message))
            ModelState.AddModelError(string.Empty, result.Message);

        return View(form);
    }

    private static string Local(string apiField) => apiField switch
    {
        "" or "$" => string.Empty,
        _ => char.ToUpperInvariant(apiField[0]) + apiField[1..]
    };
}
