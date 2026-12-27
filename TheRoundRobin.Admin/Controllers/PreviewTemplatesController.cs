using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

/// <summary>
/// The templates the lesson preview draws with, fetched from the API rather than from files copied
/// into this site at build time.
///
/// <para>
/// The preview used to name its templates in frame.html, which meant it could only ever show the
/// ones someone had remembered to add there: the two newest were invisible to it. Reading the same
/// list the app reads means the preview shows whatever is in rr_templates, including a template
/// added five minutes ago, with nothing here rebuilt.
/// </para>
/// </summary>
[Authorize]
[Route("admin/preview-templates")]
public sealed class PreviewTemplatesController(TemplateApiClient templates) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await templates.ListAsync(ct);
        if (result.Value is null) return Json(new { error = result.Message ?? "The API did not answer.", templates = Array.Empty<object>() });
        return Json(new { templates = result.Value });
    }
}
