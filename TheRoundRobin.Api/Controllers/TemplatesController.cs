using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Api.Templates;

namespace TheRoundRobin.Api.Controllers;

/// <summary>
/// The animation templates, for the app to download and cache.
///
/// <para>
/// No key: this is the same tier as the other mobile endpoints, and it carries nothing private.
/// A template is a drawing program and its styling, not content. What it does carry is code the
/// app will run, so the API must be reached over HTTPS in anything but local development, and the
/// rr_templates collection is as sensitive as the app itself.
/// </para>
/// </summary>
[ApiController]
[Route("api/templates")]
public sealed class TemplatesController(TemplateRegistry templates) : ControllerBase
{
    /// <summary>
    /// GET /api/templates — every published template, with the renderer and styling.
    /// GET /api/templates?manifest=true — names and versions only, so a cached app can ask
    /// "has anything changed?" without downloading every renderer to find out.
    /// </summary>
    [HttpGet]
    public IActionResult List([FromQuery] bool manifest = false)
    {
        var all = templates.All.OfType<DatabaseTemplateSchema>().OrderBy(t => t.Name).ToList();

        if (manifest)
            return Ok(all.Select(t => new { name = t.Name, version = t.Version }).ToList());

        return Ok(all.Select(t => new
        {
            name = t.Name,
            version = t.Version,
            summary = t.Summary,
            renderer = t.Renderer,
            css = t.Css
        }).ToList());
    }

    /// <summary>GET /api/templates/{name} — one template.</summary>
    [HttpGet("{name}")]
    public IActionResult One(string name)
    {
        if (templates.Find(name) is not DatabaseTemplateSchema t) return NotFound();
        return Ok(new { name = t.Name, version = t.Version, summary = t.Summary, renderer = t.Renderer, css = t.Css });
    }
}
