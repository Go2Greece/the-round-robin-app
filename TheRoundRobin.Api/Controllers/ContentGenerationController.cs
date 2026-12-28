using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using TheRoundRobin.Api.Admin;
using TheRoundRobin.Api.Auth;
using TheRoundRobin.Api.Templates;

namespace TheRoundRobin.Api.Controllers;

/// <summary>
/// The whole surface available to a content generator, and nothing more.
///
/// <para>
/// Behind <see cref="ApiKeyDefaults.ContentPolicy"/>, which only the ContentGeneration key
/// satisfies. That key is not a reduced administration key: it fails both administration
/// policies, so none of /api/admin is reachable with it.
/// </para>
/// <para>
/// What is deliberately absent: approving, scheduling, publishing, withdrawing, deleting,
/// creating a lesson from nothing, and anything at all to do with users, subscriptions, payments
/// or administrator credentials. A generator can take work from the queue, hand back what it
/// produced, and say that it failed. Everything else is an administrator's job, and the state
/// machine in <see cref="LessonWorkflow"/> enforces that independently of this routing.
/// </para>
/// </summary>
[ApiController]
[Route("api/content")]
[Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ContentPolicy)]
[Produces("application/json")]
public class ContentGenerationController(
    IInsightAdminStore store,
    IVendorAdminStore vendors,
    TemplateRegistry templates,
    TheRoundRobin.Api.Templates.TemplateDraftStore templateDrafts,
    TheRoundRobin.Api.Templates.ITemplateSource templateSource) : ControllerBase
{
    /// <summary>The vendors a lesson can be written for.</summary>
    // GET /api/content/vendors
    [HttpGet("vendors")]
    public async Task<ActionResult<object>> Vendors(CancellationToken ct) =>
        Ok((await vendors.ListAsync(ct))
            .Where(v => v.Active)
            .OrderBy(v => v.SortOrder).ThenBy(v => v.Name)
            .Select(v => new { slug = v.Slug, name = v.Name, label = v.Label })
            .ToList());

    /// <summary>Lessons waiting to be generated.</summary>
    // GET /api/content/pending
    [HttpGet("pending")]
    public async Task<ActionResult<List<GenerationBrief>>> Pending([FromQuery] int limit = 20, CancellationToken ct = default) =>
        Ok(await store.QueueAsync(LessonStatus.Pending, limit, ct));

    /// <summary>Lessons a reviewer has sent back for correction.</summary>
    // GET /api/content/revisions
    [HttpGet("revisions")]
    public async Task<ActionResult<List<GenerationBrief>>> Revisions([FromQuery] int limit = 20, CancellationToken ct = default) =>
        Ok(await store.QueueAsync(LessonStatus.ChangesRequested, limit, ct));

    /// <summary>One lesson's full brief, including the private instructions.</summary>
    // GET /api/content/insights/{id}
    [HttpGet("insights/{id}")]
    public async Task<ActionResult<GenerationBrief>> Get(string id, CancellationToken ct) =>
        await store.BriefAsync(id, ct) is { } brief
            ? Ok(brief)
            : Problem("There is no lesson with that id.", statusCode: StatusCodes.Status404NotFound);

    /// <summary>The animation templates that can be generated for.</summary>
    // GET /api/content/templates
    [HttpGet("templates")]
    public ActionResult<object> Templates() =>
        Ok(templates.All.OrderBy(t => t.Name).Select(t => new { name = t.Name, summary = t.Summary }).ToList());

    /// <summary>What a template expects, as JSON Schema with notes.</summary>
    // GET /api/content/templates/{name}/schema
    [HttpGet("templates/{name}/schema")]
    public IActionResult Schema(string name) =>
        templates.Find(name) is { } schema
            ? Content(schema.Schema.ToJson(), "application/json")
            : Problem($"\"{name}\" is not a template this API knows.", statusCode: StatusCodes.Status404NotFound);

    /// <summary>
    /// A finished lesson that already renders, as a worked example of the template. Reads a
    /// published lesson, so it is real content rather than a hand-written sample that can drift.
    /// </summary>
    // GET /api/content/templates/{name}/example
    [HttpGet("templates/{name}/example")]
    public async Task<ActionResult<object>> Example(string name, CancellationToken ct)
    {
        if (!templates.Knows(name))
            return Problem($"\"{name}\" is not a template this API knows.", statusCode: StatusCodes.Status404NotFound);

        // Prefer something published: that has been through review and is known good.
        var page = await store.ListAsync(new InsightQuery
        {
            Status = LessonStatuses.Store(LessonStatus.Published),
            PageSize = 100
        }, ct);

        foreach (var row in page.Items.Where(i => string.Equals(i.Template, name, StringComparison.OrdinalIgnoreCase)))
        {
            var brief = await store.BriefAsync(row.Id, ct);
            if (brief?.Content is null) continue;

            // The brief carries private instructions; an example must not.
            return Ok(new
            {
                slug = brief.Slug,
                title = brief.Title,
                vendor = brief.Vendor,
                product = brief.Product,
                template = brief.Template,
                durationSeconds = brief.DurationSeconds,
                content = brief.Content,
                body = brief.Body,
                further = brief.Further
            });
        }

        return Problem($"No published lesson uses the {name} template yet, so there is no example to show.",
            statusCode: StatusCodes.Status404NotFound);
    }

    /// <summary>Checks content against a template without submitting it.</summary>
    // POST /api/content/validate
    [HttpPost("validate")]
    public ActionResult<object> Validate([FromBody] ValidationRequest request)
    {
        var problems = templates.Validate(request.Template, MongoInsightAdminStore.ToBson(request.Content));
        return Ok(new
        {
            valid = problems.Count == 0,
            problems = problems.Select(p => new { path = p.Path, message = p.Message })
        });
    }

    /// <summary>
    /// Takes a Pending lesson. Atomic, so two generators racing for the same lesson cannot both
    /// get it: the loser is told the claim was lost.
    /// </summary>
    // POST /api/content/insights/{id}/claim
    /// <summary>
    /// Writes a new brief and, unless told otherwise, puts it in the generation queue.
    /// <para>
    /// This is the one authoring act a generation credential may perform, and it is bounded: the
    /// lesson is created in Draft and can go no further than Pending. It still has to be claimed,
    /// generated, reviewed and approved by a person before a subscriber sees it. The narrow
    /// <see cref="NewBriefRequest"/> is used rather than the administrator's own request DTO, so
    /// a publication date cannot be set from here at all.
    /// </para>
    /// </summary>
    // POST /api/content/insights
    [HttpPost("insights")]
    public async Task<ActionResult<GenerationBrief>> Create([FromBody] NewBriefRequest request, CancellationToken ct)
    {
        var created = await store.CreateAsync(request.ToInsightRequest(), ct);
        if (created.Status is not InsightWriteStatus.Ok) return Failed(created).Result!;

        var id = created.Value!.Id;

        if (!request.Queue)
            return CreatedAtAction(nameof(Get), new { id }, await store.BriefAsync(id, ct));

        // Draft to Pending, as a generator. The state machine is asked, not bypassed: if that
        // move were ever taken away this would start refusing rather than quietly still working.
        var queued = await store.MoveAsync(id, LessonStatus.Pending, new InsightActionRequest(), ct, Actor.Generator);
        if (queued.Status is not InsightWriteStatus.Ok) return Failed(queued).Result!;

        return CreatedAtAction(nameof(Get), new { id }, await store.BriefAsync(id, ct));
    }

    /// <summary>
    /// Writes a new animation template, as a draft.
    ///
    /// <para>
    /// This is the one route here that takes code rather than data, which is why it can only
    /// create and can only create a draft. A template is the JavaScript every phone downloads
    /// and runs, so the same split that governs lessons governs this: a generator may write one,
    /// only an administrator may publish it. There is no route here that publishes a template,
    /// changes one, or deletes one, and a name already in rr_templates is refused rather than
    /// overwritten, because overwriting changes how every published lesson using it draws.
    /// </para>
    ///
    /// <para>
    /// The point of it is that adding a kind of diagram stops needing a database shell. December
    /// put templates in rr_templates so a new one would be an insert rather than a release;
    /// without this route that insert still meant someone at a terminal with the Atlas
    /// connection string, which is the same bottleneck one step along.
    /// </para>
    /// </summary>
    // POST /api/content/templates
    [HttpPost("templates")]
    public async Task<ActionResult<object>> CreateTemplate([FromBody] NewTemplateRequest request, CancellationToken ct)
    {
        var result = await templateDrafts.CreateDraftAsync(request, ct);

        if (result.Status is TheRoundRobin.Api.Templates.TemplateWriteStatus.NameTaken)
            return Conflict(new { error = result.Problem });

        if (result.Status is not TheRoundRobin.Api.Templates.TemplateWriteStatus.Ok)
            return BadRequest(new { error = result.Problem });

        // So the next read sees it rather than a cached list from up to thirty seconds ago.
        templateSource.Forget();

        var doc = result.Value!;
        return Created($"/api/templates/{doc.Name}", new
        {
            name = doc.Name,
            status = doc.Status,
            version = doc.Version,
            summary = doc.Summary,
            rules = doc.Rules.Count,
            rendererBytes = doc.Renderer.Length,
            cssBytes = doc.Css.Length,
            note = "Written as a draft. It is not served to the app, and content cannot be " +
                   "validated against it, until an administrator publishes it."
        });
    }

    [HttpPost("insights/{id}/claim")]
    public async Task<ActionResult<InsightDetail>> Claim(string id, [FromBody] ClaimRequest request, CancellationToken ct)
    {
        var result = await store.ClaimAsync(id, request, ct);
        return result.Status is InsightWriteStatus.Ok ? Ok(result.Value) : Failed(result);
    }

    /// <summary>
    /// Hands back generated work. The content is validated against its template first, the
    /// previous version is kept as a revision, and the lesson moves to Awaiting Review — never
    /// any further.
    /// </summary>
    // POST /api/content/insights/{id}/submit
    [HttpPost("insights/{id}/submit")]
    public async Task<ActionResult<InsightDetail>> Submit(string id, [FromBody] GenerationSubmission submission, CancellationToken ct)
    {
        var result = await store.SubmitAsync(id, submission, ct);
        return result.Status is InsightWriteStatus.Ok ? Ok(result.Value) : Failed(result);
    }

    /// <summary>Records that generation failed and why.</summary>
    // POST /api/content/insights/{id}/fail
    [HttpPost("insights/{id}/fail")]
    public async Task<ActionResult<InsightDetail>> Fail(string id, [FromBody] FailureReport report, CancellationToken ct)
    {
        var result = await store.ReportFailureAsync(id, report, ct);
        return result.Status is InsightWriteStatus.Ok ? Ok(result.Value) : Failed(result);
    }

    private ActionResult<InsightDetail> Failed(InsightWriteResult result)
    {
        if (result.Status is InsightWriteStatus.ContentInvalid)
        {
            foreach (var problem in result.Problems) ModelState.AddModelError("Content", problem);
            return ValidationProblem(ModelState);
        }

        var code = result.Status switch
        {
            InsightWriteStatus.NotFound => StatusCodes.Status404NotFound,
            InsightWriteStatus.ClaimLost => StatusCodes.Status409Conflict,
            InsightWriteStatus.TransitionNotAllowed => StatusCodes.Status409Conflict,
            InsightWriteStatus.VersionConflict => StatusCodes.Status409Conflict,
            InsightWriteStatus.UnknownTemplate => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        };
        return Problem(result.Message, statusCode: code);
    }
}
