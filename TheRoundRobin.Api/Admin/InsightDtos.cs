using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace TheRoundRobin.Api.Admin;

// ===================================================================================
//  Responses
// ===================================================================================

/// <summary>
/// One lesson in a list. Metadata only: no animation content and nothing internal, so a list of
/// two hundred lessons stays small.
/// </summary>
public sealed class InsightSummary
{
    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Vendor { get; set; } = "";
    public string VendorLabel { get; set; } = "";
    public string Product { get; set; } = "";
    public string Title { get; set; } = "";
    public DateTime? PublishDate { get; set; }
    public int? DurationSeconds { get; set; }
    public string DurationLabel { get; set; } = "";
    public string Template { get; set; } = "";
    public LessonStatus Status { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int Version { get; set; }

    /// <summary>True once generated content exists, so a list can show what is ready to review.</summary>
    public bool HasContent { get; set; }

    /// <summary>Set while a generator holds this lesson, so a stuck job is visible.</summary>
    public DateTime? ClaimExpiresAt { get; set; }

    /// <summary>True when the claim has lapsed and the job can be recovered.</summary>
    public bool ClaimLapsed { get; set; }
}

/// <summary>
/// A whole lesson for the administration site, internal fields included.
/// <para>
/// This type must never be returned from a mobile-facing endpoint. PrivateInstructions,
/// RevisionInstructions and GenerationError are editorial information that subscribers must not
/// see. The mobile endpoints are served by MongoContentStore, which projects its own small shape
/// and never touches this class.
/// </para>
/// </summary>
public sealed class InsightDetail
{
    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Vendor { get; set; } = "";
    public string VendorLabel { get; set; } = "";
    public string Product { get; set; } = "";
    public string Title { get; set; } = "";
    public string PublicDescription { get; set; } = "";

    /// <summary>Internal. Administration and content generation only.</summary>
    public string PrivateInstructions { get; set; } = "";

    /// <summary>Internal. What the reviewer asked to be corrected.</summary>
    public string RevisionInstructions { get; set; } = "";

    public DateTime? PublishDate { get; set; }
    public int? DurationSeconds { get; set; }
    public string DurationLabel { get; set; } = "";
    public LessonStatus Status { get; set; }
    public int? MinAppVersion { get; set; }
    public string Template { get; set; } = "";

    /// <summary>
    /// The animation data, carried as free-form JSON so a template's shape is never flattened on
    /// the way through. Numbers keep their exact written form.
    /// </summary>
    public JsonNode? Content { get; set; }

    public List<string> Body { get; set; } = [];
    public FurtherReadingDto? Further { get; set; }

    /// <summary>Tick to give this lesson a page on the website. The address comes from the slug.</summary>
    public bool PublishToWeb { get; set; }

    /// <summary>The recorded voice, if one has been attached.</summary>
    public NarrationDto? Narration { get; set; }

    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? GeneratedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public int Version { get; set; }

    /// <summary>Internal. Why the last generation attempt failed.</summary>
    public string GenerationError { get; set; } = "";

    public string ClaimedBy { get; set; } = "";
    public DateTime? ClaimedAt { get; set; }
    public DateTime? ClaimExpiresAt { get; set; }
    public bool ClaimLapsed { get; set; }

    /// <summary>What an administrator may move this lesson to next, so the UI need not guess.</summary>
    public List<LessonStatus> AllowedTransitions { get; set; } = [];

    /// <summary>Anything the current content gets wrong for its template. Empty when it will render.</summary>
    public List<string> ContentProblems { get; set; } = [];
}

/// <summary>A lesson's recorded voice, as it crosses HTTP.</summary>
public sealed class NarrationDto
{
    [Required(ErrorMessage = "Give the narration a URL, or remove it.")]
    [Url(ErrorMessage = "The narration URL does not look like an address.")]
    public string Url { get; set; } = "";

    public double DurationSeconds { get; set; }

    public List<NarrationAnchorDto> Anchors { get; set; } = [];
}

public sealed class NarrationAnchorDto
{
    [Range(0, 36000, ErrorMessage = "An anchor's audio time must be a number of seconds.")]
    public double Audio { get; set; }

    [Range(0, 36000, ErrorMessage = "An anchor's animation time must be a number of seconds.")]
    public double Animation { get; set; }
}

public sealed class FurtherReadingDto
{
    [Required(ErrorMessage = "Give the further reading a label, or remove it.")]
    [StringLength(160)]
    public string Label { get; set; } = "";

    [Required(ErrorMessage = "Give the further reading a URL, or remove it.")]
    [Url(ErrorMessage = "That is not a URL.")]
    [StringLength(500)]
    public string Url { get; set; } = "";
}

public sealed class InsightPage
{
    public List<InsightSummary> Items { get; set; } = [];
    public long Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public InsightSummaryCounts Summary { get; set; } = new();
}

/// <summary>Counts over everything the filter matched, worked out before paging.</summary>
public sealed class InsightSummaryCounts
{
    public long TotalMatching { get; set; }
    public int DistinctVendors { get; set; }
    public Dictionary<string, long> ByStatus { get; set; } = [];

    /// <summary>Stored status values that are not one of the known ones, if any turn up.</summary>
    public long Other { get; set; }
}

// ===================================================================================
//  Requests
// ===================================================================================

/// <summary>Creating or updating a lesson's brief and content.</summary>
public sealed class InsightRequest : IValidatableObject
{
    [Required(ErrorMessage = "Choose a vendor.")]
    [StringLength(40)]
    public string Vendor { get; set; } = "";

    [StringLength(80)]
    public string? Product { get; set; }

    [Required(ErrorMessage = "Give the lesson a title.")]
    [StringLength(160)]
    public string Title { get; set; } = "";

    /// <summary>Left empty on create, the server makes one from the title.</summary>
    [StringLength(80)]
    [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$",
        ErrorMessage = "A slug is lower-case letters, digits and single hyphens, e.g. f5-oneconnect.")]
    public string? Slug { get; set; }

    [StringLength(600)]
    public string? PublicDescription { get; set; }

    /// <summary>Internal. The brief for whoever generates the lesson.</summary>
    [StringLength(12000)]
    public string? PrivateInstructions { get; set; }

    public DateTime? PublishDate { get; set; }

    [Range(10, 600, ErrorMessage = "A lesson runs between 10 and 600 seconds.")]
    public int? DurationSeconds { get; set; }

    [Range(1, 1000)]
    public int? MinAppVersion { get; set; }

    [StringLength(60)]
    public string? Template { get; set; }

    /// <summary>The animation data. Null leaves whatever is stored alone.</summary>
    public JsonNode? Content { get; set; }

    /// <summary>The teaching paragraphs. Null leaves them alone; an empty list clears them.</summary>
    public List<string>? Body { get; set; }

    public FurtherReadingDto? Further { get; set; }

    /// <summary>
    /// Tick to give this lesson a page on the website, linked from the app under the further
    /// reading. The address is built from the slug, so there is nothing else to fill in.
    /// </summary>
    public bool PublishToWeb { get; set; }

    /// <summary>
    /// The recorded voice. Null leaves whatever is stored alone; a narration with an empty URL
    /// removes it, which is the same shape the further reading uses.
    /// </summary>
    public NarrationDto? Narration { get; set; }

    /// <summary>
    /// The version the caller loaded. The update is refused if the stored version has moved on,
    /// so a stale editor cannot overwrite someone else's newer work. Omit on create.
    /// </summary>
    public int? Version { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext _)
    {
        if (Body is not null && Body.Count > 40)
            yield return new("A lesson should not need more than 40 paragraphs.", [nameof(Body)]);

        if (Further is not null &&
            string.IsNullOrWhiteSpace(Further.Label) && string.IsNullOrWhiteSpace(Further.Url))
            yield return new("Fill in both the further reading label and URL, or neither.", [nameof(Further)]);
    }
}

/// <summary>A workflow move asked for by an administrator.</summary>
public sealed class InsightActionRequest
{
    /// <summary>Guards against acting on a lesson that has changed since it was loaded.</summary>
    public int? Version { get; set; }

    /// <summary>Required when scheduling. Must be in the future.</summary>
    public DateTime? PublishDate { get; set; }

    /// <summary>Required when asking for changes: what the generator must put right.</summary>
    [StringLength(4000)]
    public string? RevisionInstructions { get; set; }
}

// ===================================================================================
//  Content generation (the narrow surface the MCP server talks to)
// ===================================================================================

/// <summary>A lesson handed to a generator: the brief, plus anything already produced.</summary>
public sealed class GenerationBrief
{
    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Vendor { get; set; } = "";
    public string VendorLabel { get; set; } = "";
    public string Product { get; set; } = "";
    public string Title { get; set; } = "";
    public string PublicDescription { get; set; } = "";
    public string PrivateInstructions { get; set; } = "";
    public string RevisionInstructions { get; set; } = "";
    public int? DurationSeconds { get; set; }
    public string Template { get; set; } = "";
    public LessonStatus Status { get; set; }
    public int Version { get; set; }

    /// <summary>What was produced last time, so a revision can start from it rather than scratch.</summary>
    public JsonNode? Content { get; set; }
    public List<string> Body { get; set; } = [];
    public FurtherReadingDto? Further { get; set; }
    public string GenerationError { get; set; } = "";
    public DateTime? ClaimExpiresAt { get; set; }
}

/// <summary>Taking a lesson off the queue.</summary>
public sealed class ClaimRequest
{
    /// <summary>Who is claiming, for the audit trail and for recovering abandoned work.</summary>
    [Required(ErrorMessage = "Say who is claiming the lesson.")]
    [StringLength(120)]
    public string ClaimedBy { get; set; } = "";

    /// <summary>How long the claim lasts. Beyond it the lesson can be recovered.</summary>
    [Range(1, 240)]
    public int? Minutes { get; set; }
}

/// <summary>Generated work being handed back.</summary>
public sealed class GenerationSubmission : IValidatableObject
{
    [Required(ErrorMessage = "Say who is submitting; it must match the holder of the claim.")]
    [StringLength(120)]
    public string ClaimedBy { get; set; } = "";

    [Required(ErrorMessage = "Name the template this content is for.")]
    [StringLength(60)]
    public string Template { get; set; } = "";

    [Required(ErrorMessage = "Submit the animation content.")]
    public JsonNode? Content { get; set; }

    [Required(ErrorMessage = "Submit the teaching paragraphs.")]
    public List<string> Body { get; set; } = [];

    public FurtherReadingDto? Further { get; set; }

    /// <summary>The real length of the animation, which should match content.duration.</summary>
    [Range(10, 600)]
    public int? DurationSeconds { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext _)
    {
        if (Body.Count == 0)
            yield return new("A lesson needs at least one teaching paragraph.", [nameof(Body)]);
        if (Body.Any(string.IsNullOrWhiteSpace))
            yield return new("A teaching paragraph cannot be blank.", [nameof(Body)]);
    }
}

/// <summary>A generator admitting it could not produce the lesson.</summary>
public sealed class FailureReport
{
    [Required(ErrorMessage = "Say who is reporting the failure.")]
    [StringLength(120)]
    public string ClaimedBy { get; set; } = "";

    [Required(ErrorMessage = "Explain what went wrong.")]
    [StringLength(4000)]
    public string Error { get; set; } = "";
}

// ===================================================================================
//  Query and results
// ===================================================================================

public sealed class InsightQuery
{
    public string? Vendor { get; set; }
    public string? Product { get; set; }
    public string? Status { get; set; }

    /// <summary>A whole calendar day in UTC, whatever time of day a lesson is stamped with.</summary>
    public DateOnly? Date { get; set; }

    /// <summary>Matches the title, slug or product.</summary>
    public string? Search { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;

    /// <summary>publishDate, title, updatedAt or status.</summary>
    public string? Sort { get; set; }
    public bool Descending { get; set; }
}

public enum InsightWriteStatus
{
    Ok,
    NotFound,
    SlugTaken,
    UnknownVendor,
    UnknownTemplate,
    DeleteNeedsDraft,
    VersionConflict,
    TransitionNotAllowed,
    ClaimLost,
    ContentInvalid,
    Invalid
}

/// <summary>What a write did, or why it did nothing.</summary>
public sealed class InsightWriteResult
{
    public InsightWriteStatus Status { get; set; }
    public InsightDetail? Value { get; set; }
    public string Message { get; set; } = "";

    /// <summary>Which field was wrong, when one field was.</summary>
    public string? Field { get; set; }

    /// <summary>Everything the content got wrong, when the content was the problem.</summary>
    public List<string> Problems { get; set; } = [];

    public static InsightWriteResult Ok(InsightDetail value) => new() { Status = InsightWriteStatus.Ok, Value = value };

    public static InsightWriteResult Fail(InsightWriteStatus status, string message, string? field = null) =>
        new() { Status = status, Message = message, Field = field };

    public static InsightWriteResult BadContent(IEnumerable<string> problems) => new()
    {
        Status = InsightWriteStatus.ContentInvalid,
        Message = "The animation content does not match its template.",
        Field = "Content",
        Problems = [.. problems]
    };
}

/// <summary>
/// What a generation credential may send when writing a brief of its own.
/// <para>
/// Deliberately narrower than <see cref="InsightRequest"/>: there is no publishDate, no body, no
/// content and no version. A generator describes the lesson it intends to write; it does not get
/// to decide when a lesson goes out, and it fills in the content later through the claim and
/// submit path like any other job, so the same template validation applies.
/// </para>
/// </summary>
public sealed class NewBriefRequest : IValidatableObject
{
    [Required(ErrorMessage = "Name the vendor this lesson is for.")]
    [StringLength(40)]
    public string Vendor { get; set; } = "";

    [Required(ErrorMessage = "Give the lesson a title.")]
    [StringLength(160)]
    public string Title { get; set; } = "";

    [StringLength(80)]
    public string? Product { get; set; }

    [StringLength(80)]
    [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$",
        ErrorMessage = "A slug is lower-case letters, digits and single hyphens, e.g. f5-oneconnect.")]
    public string? Slug { get; set; }

    [StringLength(600)]
    public string? PublicDescription { get; set; }

    [StringLength(12000)]
    public string? PrivateInstructions { get; set; }

    [Range(10, 600, ErrorMessage = "A lesson runs between 10 and 600 seconds.")]
    public int? DurationSeconds { get; set; }

    [StringLength(60)]
    public string? Template { get; set; }

    [Range(1, 1000)]
    public int? MinAppVersion { get; set; }

    /// <summary>
    /// True puts the brief straight in the generation queue, which is the usual case: a brief
    /// written in order to be generated. False leaves it in Draft for a person to look at first.
    /// </summary>
    public bool Queue { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext _)
    {
        // Queuing means "ready to generate", and generation cannot start without knowing which
        // template to write for. Caught here so the brief is refused whole rather than created
        // and then stuck.
        if (Queue && string.IsNullOrWhiteSpace(Template))
            yield return new(
                "Name the animation template before queuing this brief, or send queue: false to leave it as a draft.",
                [nameof(Template)]);
    }

    /// <summary>The wider request the store takes, with the fields a generator may not set left unset.</summary>
    public InsightRequest ToInsightRequest() => new()
    {
        Vendor = Vendor,
        Title = Title,
        Product = Product,
        Slug = Slug,
        PublicDescription = PublicDescription,
        PrivateInstructions = PrivateInstructions,
        DurationSeconds = DurationSeconds,
        Template = Template,
        MinAppVersion = MinAppVersion
    };
}
