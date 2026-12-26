using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

/// <summary>
/// Vendor management. Every read and write goes through the administration API; this site holds
/// no database connection. The administrator login guards it, by the fallback policy in Program.cs.
/// </summary>
[Route("admin/vendors")]
public class VendorsController(VendorApiClient vendors) : Controller
{
    // GET /admin/vendors
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await vendors.ListAsync(ct);
        if (!result.Ok) TempData["Error"] = result.Message;
        return View(result.Value ?? []);
    }

    // GET /admin/vendors/create
    [HttpGet("create")]
    public IActionResult Create() => View("Form", new VendorForm { Active = true, SortOrder = 0 });

    // POST /admin/vendors/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VendorForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", form);

        var result = await vendors.CreateAsync(form, ct);
        if (result.Ok)
        {
            TempData["Success"] = $"\"{result.Value!.Name}\" was created.";
            return RedirectToAction(nameof(Details), new { id = result.Value.Id });
        }

        Explain(result);
        return View("Form", form);
    }

    // GET /admin/vendors/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> Details(string id, CancellationToken ct)
    {
        var result = await vendors.GetAsync(id, ct);
        if (result.Ok && result.Value is not null) return View(result.Value);

        if (result.NotFound) return NotFoundPage();
        TempData["Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // GET /admin/vendors/{id}/edit
    [HttpGet("{id}/edit")]
    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        var result = await vendors.GetAsync(id, ct);
        if (result.Ok && result.Value is not null) return View("Form", VendorForm.From(result.Value));

        if (result.NotFound) return NotFoundPage();
        TempData["Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // POST /admin/vendors/{id}/edit
    [HttpPost("{id}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, VendorForm form, CancellationToken ct)
    {
        form.Id = id;
        if (!ModelState.IsValid) return View("Form", form);

        var result = await vendors.UpdateAsync(id, form, ct);
        if (result.Ok)
        {
            TempData["Success"] = $"\"{result.Value!.Name}\" was saved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (result.NotFound) return NotFoundPage();
        Explain(result);
        return View("Form", form);
    }

    // POST /admin/vendors/{id}/delete
    [HttpPost("{id}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, string? name, CancellationToken ct)
    {
        var result = await vendors.DeleteAsync(id, ct);

        if (result.Ok) TempData["Success"] = $"\"{name}\" was deleted.";
        else TempData["Error"] = result.Message;

        // A refused delete goes back to the vendor, so the reason is read beside the thing it is about.
        return result.Ok || result.NotFound
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Puts the API's complaint where the page can show it, field by field where it said so.</summary>
    private void Explain<T>(ApiResult<T> result)
    {
        foreach (var (field, messages) in result.FieldErrors)
            foreach (var message in messages)
                ModelState.AddModelError(Local(field), message);

        if (result.FieldErrors.Count == 0 && !string.IsNullOrWhiteSpace(result.Message))
            ModelState.AddModelError(string.Empty, result.Message);
    }

    /// <summary>The API names a field as it appears in JSON; the form uses the C# name.</summary>
    private static string Local(string apiField) => apiField switch
    {
        "" or "$" => string.Empty,
        _ => char.ToUpperInvariant(apiField[0]) + apiField[1..]
    };

    private IActionResult NotFoundPage()
    {
        TempData["Error"] = "That vendor no longer exists.";
        return RedirectToAction(nameof(Index));
    }
}
