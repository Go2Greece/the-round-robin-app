using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Api.Admin;
using TheRoundRobin.Api.Auth;
using MongoDB.Bson;
using TheRoundRobin.Api.Templates;

namespace TheRoundRobin.Api.Controllers;

/// <summary>
/// Lessons, for the administration site.
///
/// <para>
/// Behind the administration keys: a read key for GET, the read-write key for everything that
/// changes something. The content-generation key does not open any of this, by design.
/// </para>
/// </summary>
[ApiController]
[Route("api/admin/insights")]
[Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ReadPolicy)]
[Produces("application/json")]
public class AdminInsightsController(
    IInsightAdminStore store,
    IInsightRevisionStore revisions,
    TemplateRegistry templates) : ControllerBase
{
    // GET /api/admin/insights?vendor=&product=&status=&date=&search=&page=&pageSize=&sort=&descending=
    // Every filter is optional. With none, every lesson is returned.
    [HttpGet]
    public async Task<ActionResult<InsightPage>> List(
        [FromQuery] string? vendor, [FromQuery] string? product, [FromQuery] string? status,
        [FromQuery] DateOnly? date, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? sort = null, [FromQuery] bool descending = false,
        CancellationToken ct = default) =>
        Ok(await store.ListAsync(new InsightQuery
        {
            Vendor = vendor, Product = product, Status = status, Date = date, Search = search,
            Page = page, PageSize = pageSize, Sort = sort, Descending = descending
        }, ct));

    // GET /api/admin/insights/statuses
    [HttpGet("statuses")]
    public ActionResult<List<object>> Statuses() =>
        Ok(LessonStatuses.All.Select(s => new
        {
            value = LessonStatuses.Store(s),
            label = LessonStatuses.Label(s)
        }).ToList());

    // GET /api/admin/insights/templates
    [HttpGet("templates")]
    public ActionResult<List<object>> Templates() =>
        Ok(templates.All.OrderBy(t => t.Name)
            .Select(t => new { name = t.Name, summary = t.Summary }).ToList());

    // GET /api/admin/insights/templates/{name}/schema
    [HttpGet("templates/{name}/schema")]
    public IActionResult TemplateSchema(string name)
    {
        var schema = templates.Find(name);
        return schema is null
            ? Problem($"\"{name}\" is not a template this API knows.", statusCode: StatusCodes.Status404NotFound)
            : Content(schema.Schema.ToJson(), "application/json");
    }

    // POST /api/admin/insights/validate — check content without saving, for the editor.
    [HttpPost("validate")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public ActionResult<object> Validate([FromBody] ValidationRequest request)
    {
        var problems = templates.Validate(request.Template, MongoInsightAdminStore.ToBson(request.Content));
        return Ok(new
        {
            valid = problems.Count == 0,
            problems = problems.Select(p => new { path = p.Path, message = p.Message })
        });
    }

    // GET /api/admin/insights/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<InsightDetail>> Get(string id, CancellationToken ct) =>
        await store.GetAsync(id, ct) is { } insight
            ? Ok(insight)
            : Problem("There is no lesson with that id.", statusCode: StatusCodes.Status404NotFound);

    // GET /api/admin/insights/{id}/revisions
    [HttpGet("{id}/revisions")]
    public async Task<ActionResult<List<InsightRevision>>> Revisions(string id, CancellationToken ct) =>
        Ok(await revisions.ListAsync(id, ct));

    // GET /api/admin/insights/revisions/{revisionId}
    [HttpGet("revisions/{revisionId}")]
    public async Task<ActionResult<InsightRevision>> Revision(string revisionId, CancellationToken ct) =>
        await revisions.GetAsync(revisionId, ct) is { } revision
            ? Ok(revision)
            : Problem("There is no revision with that id.", statusCode: StatusCodes.Status404NotFound);

    // ---- writes ------------------------------------------------------------------

    [HttpPost]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<InsightDetail>> Create([FromBody] InsightRequest request, CancellationToken ct)
    {
        var result = await store.CreateAsync(request, ct);
        return result.Status is InsightWriteStatus.Ok
            ? CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value)
            : Failed(result);
    }

    [HttpPut("{id}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<InsightDetail>> Update(string id, [FromBody] InsightRequest request, CancellationToken ct)
    {
        var result = await store.UpdateAsync(id, request, ct);
        return result.Status is InsightWriteStatus.Ok ? Ok(result.Value) : Failed(result);
    }

    [HttpDelete("{id}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var result = await store.DeleteAsync(id, ct);
        return result.Status is InsightWriteStatus.Ok ? NoContent() : Failed(result).Result!;
    }

    [HttpPost("{id}/duplicate")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<InsightDetail>> Duplicate(string id, CancellationToken ct)
    {
        var result = await store.DuplicateAsync(id, ct);
        return result.Status is InsightWriteStatus.Ok
            ? CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value)
            : Failed(result);
    }

    // ---- the workflow, one route per move -----------------------------------------

    [HttpPost("{id}/submit")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public Task<ActionResult<InsightDetail>> Submit(string id, [FromBody] InsightActionRequest r, CancellationToken ct) =>
        Move(id, LessonStatus.Pending, r, ct);

    [HttpPost("{id}/approve")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public Task<ActionResult<InsightDetail>> Approve(string id, [FromBody] InsightActionRequest r, CancellationToken ct) =>
        Move(id, LessonStatus.Approved, r, ct);

    [HttpPost("{id}/request-changes")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public Task<ActionResult<InsightDetail>> RequestChanges(string id, [FromBody] InsightActionRequest r, CancellationToken ct) =>
        Move(id, LessonStatus.ChangesRequested, r, ct);

    [HttpPost("{id}/schedule")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public Task<ActionResult<InsightDetail>> Schedule(string id, [FromBody] InsightActionRequest r, CancellationToken ct) =>
        Move(id, LessonStatus.Scheduled, r, ct);

    [HttpPost("{id}/publish")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public Task<ActionResult<InsightDetail>> Publish(string id, [FromBody] InsightActionRequest r, CancellationToken ct) =>
        Move(id, LessonStatus.Published, r, ct);

    [HttpPost("{id}/withdraw")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public Task<ActionResult<InsightDetail>> Withdraw(string id, [FromBody] InsightActionRequest r, CancellationToken ct) =>
        Move(id, LessonStatus.Withdrawn, r, ct);

    /// <summary>Puts a failed lesson back in the generation queue.</summary>
    [HttpPost("{id}/retry")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public Task<ActionResult<InsightDetail>> Retry(string id, [FromBody] InsightActionRequest r, CancellationToken ct) =>
        Move(id, LessonStatus.Pending, r, ct);

    /// <summary>Takes a lesson back to Draft, which also releases any claim on it.</summary>
    [HttpPost("{id}/revert-to-draft")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public Task<ActionResult<InsightDetail>> RevertToDraft(string id, [FromBody] InsightActionRequest r, CancellationToken ct) =>
        Move(id, LessonStatus.Draft, r, ct);

    /// <summary>Puts every lapsed generation job back in the queue.</summary>
    [HttpPost("recover-abandoned")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<object>> RecoverAbandoned(CancellationToken ct) =>
        Ok(new { recovered = await store.RecoverAbandonedAsync(ct) });

    private async Task<ActionResult<InsightDetail>> Move(
        string id, LessonStatus to, InsightActionRequest request, CancellationToken ct)
    {
        var result = await store.MoveAsync(id, to, request ?? new InsightActionRequest(), ct);
        return result.Status is InsightWriteStatus.Ok ? Ok(result.Value) : Failed(result);
    }

    /// <summary>Turns a store refusal into the right status code and a readable message.</summary>
    private ActionResult<InsightDetail> Failed(InsightWriteResult result)
    {
        if (result.Status is InsightWriteStatus.ContentInvalid)
        {
            foreach (var problem in result.Problems) ModelState.AddModelError("Content", problem);
            return ValidationProblem(ModelState);
        }

        if (result.Field is not null && result.Status is
            InsightWriteStatus.Invalid or InsightWriteStatus.UnknownVendor or InsightWriteStatus.UnknownTemplate)
        {
            ModelState.AddModelError(result.Field, result.Message);
            return ValidationProblem(ModelState);
        }

        var code = result.Status switch
        {
            InsightWriteStatus.NotFound => StatusCodes.Status404NotFound,
            InsightWriteStatus.SlugTaken => StatusCodes.Status409Conflict,
            InsightWriteStatus.DeleteNeedsDraft => StatusCodes.Status409Conflict,
            InsightWriteStatus.VersionConflict => StatusCodes.Status409Conflict,
            InsightWriteStatus.TransitionNotAllowed => StatusCodes.Status409Conflict,
            InsightWriteStatus.ClaimLost => StatusCodes.Status409Conflict,
            InsightWriteStatus.UnknownVendor => StatusCodes.Status422UnprocessableEntity,
            InsightWriteStatus.UnknownTemplate => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        };
        return Problem(result.Message, statusCode: code);
    }
}

/// <summary>Content to check without saving it.</summary>
public sealed class ValidationRequest
{
    public string? Template { get; set; }
    public System.Text.Json.Nodes.JsonNode? Content { get; set; }
}
