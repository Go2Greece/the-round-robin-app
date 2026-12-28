using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using TheRoundRobin.Api.Auth;
using TheRoundRobin.Api.Templates;

namespace TheRoundRobin.Api.Controllers;

/// <summary>
/// The administrator's view of rr_templates, and the only place a template is published.
///
/// <para>
/// A generator can write a template but never let it out; this is the other half. It is behind
/// the administration keys like every other /api/admin route, which means the ContentGeneration
/// key is refused here, so the split holds whatever the routing.
/// </para>
/// </summary>
[ApiController]
[Route("api/admin/templates")]
[Produces("application/json")]
public sealed class AdminTemplatesController(TemplateDraftStore store, ITemplateSource source) : ControllerBase
{
    /// <summary>Every template with its status, draft included.</summary>
    [HttpGet("")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ReadPolicy)]
    public async Task<ActionResult<object>> List(CancellationToken ct)
    {
        var docs = await store.ListAllAsync(ct);
        return Ok(docs.Select(d => new
        {
            name = d.Name,
            summary = d.Summary,
            version = d.Version,
            // A document written before the status field existed has none, and reads as
            // published, which is how the rest of the API treats it.
            status = string.IsNullOrWhiteSpace(d.Status) ? "published" : d.Status,
            rules = d.Rules.Count,
            rendererBytes = d.Renderer.Length,
            cssBytes = d.Css.Length,
            updatedAt = d.UpdatedAt
        }));
    }

    /// <summary>The renderer, the CSS and the schema, for reviewing a draft before publishing it.</summary>
    [HttpGet("{name}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ReadPolicy)]
    public async Task<ActionResult<object>> Get(string name, CancellationToken ct)
    {
        var doc = (await store.ListAllAsync(ct)).FirstOrDefault(d => d.Name == name);
        if (doc is null) return NotFound();

        return Ok(new
        {
            name = doc.Name,
            summary = doc.Summary,
            version = doc.Version,
            status = string.IsNullOrWhiteSpace(doc.Status) ? "published" : doc.Status,
            renderer = doc.Renderer,
            css = doc.Css,
            schema = System.Text.Json.Nodes.JsonNode.Parse(doc.Schema.ToJson()),
            rules = doc.Rules
        });
    }

    /// <summary>
    /// Changes a template that exists. The name is not editable: it is the join key between a
    /// lesson and its template, so renaming means creating the new name and withdrawing the
    /// old, which is a decision rather than an edit.
    /// </summary>
    [HttpPut("{name}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<object>> Update(string name, [FromBody] NewTemplateRequest request, CancellationToken ct)
    {
        var result = await store.UpdateAsync(name, request, ct);
        if (result.Status is not TemplateWriteStatus.Ok) return BadRequest(new { error = result.Problem });

        source.Forget();
        var doc = result.Value!;
        return Ok(new { name = doc.Name, version = doc.Version, status = doc.Status });
    }

    [HttpPost("{name}/publish")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public Task<ActionResult<object>> Publish(string name, CancellationToken ct) => Move(name, "published", ct);

    /// <summary>
    /// Back to draft. Not a delete: a template a lesson names has to keep existing, or the
    /// lesson has nothing to draw. This takes it out of service and leaves it reviewable.
    /// </summary>
    [HttpPost("{name}/withdraw")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public Task<ActionResult<object>> Withdraw(string name, CancellationToken ct) => Move(name, "draft", ct);

    private async Task<ActionResult<object>> Move(string name, string status, CancellationToken ct)
    {
        var result = await store.SetStatusAsync(name, status, ct);
        if (result.Status is not TemplateWriteStatus.Ok) return BadRequest(new { error = result.Problem });

        // The cache is 30 seconds, and an administrator who publishes a template then goes to use
        // it should not meet "no such template" for half a minute.
        source.Forget();
        return Ok(new { name = result.Value!.Name, status = result.Value.Status });
    }
}
