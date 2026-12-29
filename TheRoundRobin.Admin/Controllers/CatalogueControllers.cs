using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

/// <summary>
/// What a catalogue calls itself on screen. The pages are shared, so the words that differ between
/// products and roles are supplied here rather than written twice into two sets of views.
/// </summary>
/// <param name="Title">The page heading, plural: "Products".</param>
/// <param name="Sub">The line under it.</param>
/// <param name="Noun">One of them, lower case: "product".</param>
/// <param name="Collection">The collection, for the empty state: "rr_products".</param>
public sealed record CatalogueChrome(string Title, string Sub, string Noun, string Collection);

/// <summary>
/// Products and roles. Every read and write goes through the administration API; this site holds
/// no database connection. The administrator login guards it, by the fallback policy in Program.cs.
/// <para>
/// Both catalogues are the same six pages over the same shape, so the controller is written once
/// and the two below give it a route and its wording. The views live in Views/Shared.
/// </para>
/// </summary>
public abstract class CatalogueControllerBase(CatalogueApiClient items, CatalogueChrome chrome) : Controller
{
    private IActionResult Page(string view, object model)
    {
        ViewData["Title"] = chrome.Title;
        ViewData["Nav"] = chrome.Title;
        ViewData["Chrome"] = chrome;
        return View(view, model);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await items.ListAsync(ct);
        if (!result.Ok) TempData["Error"] = result.Message;
        return Page("CatalogueIndex", result.Value ?? []);
    }

    [HttpGet("create")]
    public IActionResult Create() => Page("CatalogueForm", new CatalogueForm { Active = true, SortOrder = 0 });

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CatalogueForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return Page("CatalogueForm", form);

        var result = await items.CreateAsync(form, ct);
        if (result.Ok)
        {
            TempData["Success"] = $"\"{result.Value!.Name}\" was created.";
            return RedirectToAction(nameof(Details), new { id = result.Value.Id });
        }

        Explain(result);
        return Page("CatalogueForm", form);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Details(string id, CancellationToken ct)
    {
        var result = await items.GetAsync(id, ct);
        if (result.Ok && result.Value is not null) return Page("CatalogueDetails", result.Value);

        if (result.NotFound) return NotFoundPage();
        TempData["Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id}/edit")]
    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        var result = await items.GetAsync(id, ct);
        if (result.Ok && result.Value is not null) return Page("CatalogueForm", CatalogueForm.From(result.Value));

        if (result.NotFound) return NotFoundPage();
        TempData["Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, CatalogueForm form, CancellationToken ct)
    {
        form.Id = id;
        if (!ModelState.IsValid) return Page("CatalogueForm", form);

        var result = await items.UpdateAsync(id, form, ct);
        if (result.Ok)
        {
            TempData["Success"] = $"\"{result.Value!.Name}\" was saved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (result.NotFound) return NotFoundPage();
        Explain(result);
        return Page("CatalogueForm", form);
    }

    [HttpPost("{id}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, string? name, CancellationToken ct)
    {
        var result = await items.DeleteAsync(id, ct);

        if (result.Ok) TempData["Success"] = $"\"{name}\" was deleted.";
        else TempData["Error"] = result.Message;

        // A refused delete goes back to the entry, so the reason is read beside the thing it is about.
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
        TempData["Error"] = $"That {chrome.Noun} no longer exists.";
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>rr_products: the four applications a lesson can belong to.</summary>
[Route("admin/products")]
public sealed class ProductsController(ProductApiClient products) : CatalogueControllerBase(products, new(
    "Products",
    "The applications a lesson can belong to. A lesson naming no product belongs to The Round Robin.",
    "product",
    "rr_products"));

/// <summary>rr_roles: the professional roles a lesson can be aimed at.</summary>
[Route("admin/roles")]
public sealed class RolesController(RoleApiClient roles) : CatalogueControllerBase(roles, new(
    "Roles",
    "The professional roles a lesson can be aimed at. A lesson naming no role is for every role.",
    "role",
    "rr_roles"));
