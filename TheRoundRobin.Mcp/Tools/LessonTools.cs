using System.ComponentModel;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace TheRoundRobin.Mcp.Tools;

/// <summary>
/// Everything a model can do with The Round Robin's lesson queue.
///
/// <para>
/// A lesson can be written from nothing with create_insight, which is the point of this server:
/// a brief in, a finished lesson waiting for review out. That act is bounded. The lesson is
/// created as a draft and can go no further than pending, and there is deliberately no tool for
/// publishing, approving, scheduling, deleting, or anything to do with users, subscriptions,
/// payments or administrator credentials. The key these tools use
/// could not do those things in any case: the API refuses them for a content-generation key, and
/// the editorial state machine refuses them again regardless of routing. The furthest a lesson
/// can be moved from here is Awaiting Review, where a person picks it up.
/// </para>
/// </summary>
[McpServerToolType]
public static class LessonTools
{
    // A parameter the description calls optional must carry a C# default, or the generated JSON
    // Schema lists it as required and a model that leaves it out gets "An error occurred invoking
    // ..." instead of the default the description promised. Six of these tools said "Optional" or
    // "Default 20" and demanded the argument anyway; calling list_pending_insights with no
    // arguments failed outright. Every one of them already handled the unset value in its body,
    // so only the signatures were wrong. CancellationToken takes a default too, because C# needs
    // every optional parameter to come after the required ones and it sits last.

    [McpServerTool(Name = "list_vendors")]
    [Description("The vendors a lesson can be written for. Use the slug when creating or filtering.")]
    public static Task<string> ListVendors(RoundRobinApi api, CancellationToken ct) =>
        Call(api.GetAsync("api/content/vendors", ct));

    [McpServerTool(Name = "create_insight")]
    [Description(
        "Writes a new lesson brief and, by default, puts it straight in the generation queue so " +
        "it can be claimed and written. Use this to start lessons from nothing, for example ten " +
        "on one vendor: call it once per lesson. The lesson is created as a draft and goes no " +
        "further than pending; a person reviews and publishes it. Check list_vendors for the " +
        "vendor slug and list_templates for the template before calling.")]
    public static Task<string> Create(
        RoundRobinApi api,
        [Description("The vendor slug, as list_vendors gives it, e.g. \"f5\".")] string vendor,
        [Description("The lesson title a subscriber will read.")] string title,
        [Description("The animation template, e.g. \"connection-flow\". Needed unless queue is false.")] string template,
        [Description("The brief: what the lesson must teach and what the animation should show. This is the single biggest influence on what gets written, so be specific.")] string privateInstructions,
        [Description("The product or module, e.g. \"LTM\". Optional.")] string? product = null,
        [Description("The lesson's slug, its id in the app and in a URL. Optional: left out, it is made from the vendor and the title. Lower-case letters, digits and single hyphens; it is given the vendor prefix if it has none.")] string? slug = null,
        [Description("A one-line description subscribers can see. Optional.")] string? publicDescription = null,
        [Description("Target length in seconds, 10 to 600. Optional; 60 to 90 is usual.")] int durationSeconds = 0,
        [Description("False to leave it as a draft for a person to look at instead of queuing it. Default true.")] bool queue = true,
        CancellationToken ct = default) =>
        Call(api.PostAsync("api/content/insights", new
        {
            Vendor = vendor,
            Title = title,
            Slug = slug,
            Template = template,
            PrivateInstructions = privateInstructions,
            Product = product,
            PublicDescription = publicDescription,
            DurationSeconds = durationSeconds <= 0 ? (int?)null : durationSeconds,
            Queue = queue
        }, ct));

    [McpServerTool(Name = "list_pending_insights")]
    [Description(
        "Lessons waiting to be generated, oldest first. Each carries its brief, including the " +
        "private instructions. Claim one with claim_insight before working on it.")]
    public static Task<string> ListPending(
        RoundRobinApi api,
        [Description("How many to return. Default 20.")] int limit = 0,
        CancellationToken ct = default) =>
        Call(api.GetAsync($"api/content/pending?limit={Clamp(limit)}", ct));

    [McpServerTool(Name = "list_revision_requests")]
    [Description(
        "Lessons a reviewer sent back for correction. Each carries revisionInstructions saying " +
        "what to put right, and the content that was rejected, so a revision can start from it.")]
    public static Task<string> ListRevisions(
        RoundRobinApi api,
        [Description("How many to return. Default 20.")] int limit = 0,
        CancellationToken ct = default) =>
        Call(api.GetAsync($"api/content/revisions?limit={Clamp(limit)}", ct));

    [McpServerTool(Name = "get_insight")]
    [Description(
        "One lesson in full: the brief, the private instructions, any revision instructions, and " +
        "whatever content was generated before. Read this before generating anything.")]
    public static Task<string> GetInsight(
        RoundRobinApi api,
        [Description("The lesson's id, as listed.")] string insightId,
        CancellationToken ct) =>
        Call(api.GetAsync($"api/content/insights/{Uri.EscapeDataString(insightId)}", ct));

    [McpServerTool(Name = "claim_insight")]
    [Description(
        "Takes a Pending lesson so no one else works on it. Atomic: if another generator got " +
        "there first this refuses, and you should move on to the next lesson rather than retry. " +
        "The claim expires, after which the lesson returns to the queue, so submit within it.")]
    public static Task<string> Claim(
        RoundRobinApi api,
        [Description("The lesson's id.")] string insightId,
        [Description("Who is claiming it, e.g. \"claude-code\". Must be given again when submitting.")] string claimedBy,
        [Description("How long to hold it, in minutes. Default 30.")] int minutes = 0,
        CancellationToken ct = default) =>
        Call(api.PostAsync($"api/content/insights/{Uri.EscapeDataString(insightId)}/claim",
            new { ClaimedBy = claimedBy, Minutes = minutes <= 0 ? 30 : Math.Min(minutes, 240) }, ct));

    [McpServerTool(Name = "list_templates")]
    [Description("The animation templates a lesson can use, with a line on what each suits.")]
    public static Task<string> ListTemplates(RoundRobinApi api, CancellationToken ct) =>
        Call(api.GetAsync("api/content/templates", ct));

    [McpServerTool(Name = "get_template_schema")]
    [Description(
        "What a template's animation content must look like: JSON Schema, plus the rules the " +
        "renderer imposes that a schema cannot express. Read this before writing any content, " +
        "because content that does not satisfy it is refused on submission.")]
    public static Task<string> GetTemplateSchema(
        RoundRobinApi api,
        [Description("The template name, e.g. \"connection-flow\".")] string template,
        CancellationToken ct) =>
        Call(api.GetAsync($"api/content/templates/{Uri.EscapeDataString(template)}/schema", ct));

    [McpServerTool(Name = "get_example_insight")]
    [Description(
        "A finished, published lesson using this template, as a worked example. Real content that " +
        "renders in the app, not a sample that can drift from it. Read one before writing your first.")]
    public static Task<string> GetExample(
        RoundRobinApi api,
        [Description("The template name, e.g. \"connection-flow\".")] string template,
        CancellationToken ct) =>
        Call(api.GetAsync($"api/content/templates/{Uri.EscapeDataString(template)}/example", ct));

    [McpServerTool(Name = "validate_content")]
    [Description(
        "Checks animation content against a template without submitting it. Use this while " +
        "drafting: it returns the same problems submission would, so you can fix them first.")]
    public static Task<string> Validate(
        RoundRobinApi api,
        [Description("The template name.")] string template,
        [Description("The animation content, as a JSON object.")] JsonNode content,
        CancellationToken ct) =>
        Call(api.PostAsync("api/content/validate", new { Template = template, Content = content }, ct));

    [McpServerTool(Name = "submit_insight")]
    [Description(
        "Hands back a generated lesson. The content is validated against its template first and " +
        "the whole submission is refused if anything is wrong, so nothing half-finished is stored. " +
        "Whatever was there before is kept as a revision. The lesson moves to Awaiting Review — " +
        "never further: a person approves and publishes it.")]
    public static Task<string> Submit(
        RoundRobinApi api,
        [Description("The lesson's id.")] string insightId,
        [Description("The same name used to claim it.")] string claimedBy,
        [Description("The template this content is for.")] string template,
        [Description("The animation content, matching the template's schema.")] JsonNode content,
        [Description("The teaching paragraphs shown under the animation. At least one, none blank.")] string[] body,
        [Description("The real length in seconds; should match content.duration.")] int durationSeconds,
        [Description("Optional further reading label, e.g. \"K7208, Overview of the OneConnect profile\".")] string? furtherLabel = null,
        [Description("Optional further reading URL.")] string? furtherUrl = null,
        CancellationToken ct = default) =>
        Call(api.PostAsync($"api/content/insights/{Uri.EscapeDataString(insightId)}/submit", new
        {
            ClaimedBy = claimedBy,
            Template = template,
            Content = content,
            Body = body,
            DurationSeconds = durationSeconds <= 0 ? (int?)null : durationSeconds,
            Further = string.IsNullOrWhiteSpace(furtherUrl) ? null
                : new { Label = furtherLabel ?? furtherUrl, Url = furtherUrl }
        }, ct));

    [McpServerTool(Name = "report_failure")]
    [Description(
        "Records that a lesson could not be generated, and why. Use this rather than leaving a " +
        "claim to expire: it tells the administrator what happened. Be specific — the explanation " +
        "is what they will read.")]
    public static Task<string> ReportFailure(
        RoundRobinApi api,
        [Description("The lesson's id.")] string insightId,
        [Description("The same name used to claim it.")] string claimedBy,
        [Description("What went wrong, in enough detail for an administrator to act on.")] string error,
        CancellationToken ct) =>
        Call(api.PostAsync($"api/content/insights/{Uri.EscapeDataString(insightId)}/fail",
            new { ClaimedBy = claimedBy, Error = error }, ct));

    [McpServerTool(Name = "create_template"), Description(
        "Adds a new animation template, as a draft. Use it when no existing template can draw a " +
        "lesson: list_templates first, and only add one when the answer is genuinely no, because " +
        "a near-enough existing template is better than a new one nobody else will reuse. " +
        "A template is the JavaScript the app downloads and runs, so this writes a draft that an " +
        "administrator must publish before any lesson can use it or the app can draw it. There is " +
        "no tool that publishes, changes or deletes one, and a name already in use is refused " +
        "rather than overwritten. Returns the name to use as a lesson's template once published.")]
    public static Task<string> CreateTemplate(
        RoundRobinApi api,
        [Description("The template's name, which a lesson names to use it. Lower-case letters, digits and single hyphens, e.g. \"monitor-state\".")] string name,
        [Description("One line on what it draws and what it suits, shown in the template picker.")] string summary,
        [Description("The JavaScript that draws it. It must assign to RR.templates['<name>'] an object with a mount(frame, content) function returning { duration, render(second), setCaptions, destroy }. Draw on the 378 x 420 stage the other templates use.")] string renderer,
        [Description("JSON Schema for the content an author supplies. Require every field the renderer reads, or a lesson will pass validation and then fail to draw.")] JsonNode schema,
        [Description("The CSS it needs. Prefix every selector, e.g. \".ms-\", so it cannot touch the app's own shell.")] string? css = null,
        [Description("What the schema cannot express, as rule objects: kind, path, and the fields that kind takes. Kinds: range, reference, compare, ascending, startsAt, noOverlap, countWhere, sameLength.")] JsonNode? rules = null,
        CancellationToken ct = default) =>
        Call(api.PostAsync("api/content/templates", new
        {
            name,
            summary,
            renderer,
            css = css ?? "",
            schema,
            rules = rules ?? new JsonArray()
        }, ct));

    // -------------------------------------------------------------------------------

    private static int Clamp(int limit) => limit <= 0 ? 20 : Math.Min(limit, 100);

    /// <summary>
    /// Returns the API's own words when it refuses, rather than throwing. A refusal is usually
    /// something the model can act on — claim lost, content invalid — so it belongs in the answer.
    /// </summary>
    private static async Task<string> Call(Task<JsonNode?> work)
    {
        try
        {
            return RoundRobinApi.Render(await work);
        }
        catch (RoundRobinApi.ApiException e)
        {
            return e.Message;
        }
    }
}
