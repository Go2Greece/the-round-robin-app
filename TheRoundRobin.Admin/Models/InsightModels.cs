using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;

namespace TheRoundRobin.Admin.Models;

/// <summary>Mirrors the API's lesson statuses. Serialised by name.</summary>
public enum LessonStatus
{
    Draft, Pending, Generating, AwaitingReview, ChangesRequested,
    Approved, Scheduled, Published, Failed, Withdrawn
}

public static class LessonStatusText
{
    /// <summary>"Awaiting Review".</summary>
    public static string Label(LessonStatus s) =>
        System.Text.RegularExpressions.Regex.Replace(s.ToString(), "([a-z])([A-Z])", "$1 $2");

    /// <summary>The CSS suffix for the badge, e.g. pill-awaitingreview.</summary>
    public static string Css(LessonStatus s) => s.ToString().ToLowerInvariant();
}

public sealed class Insight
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
    public bool HasContent { get; set; }
    public DateTime? ClaimExpiresAt { get; set; }
    public bool ClaimLapsed { get; set; }

    public string VendorName => string.IsNullOrWhiteSpace(VendorLabel) ? Vendor : VendorLabel;
}

public sealed class InsightDetail
{
    /// <summary>Whether the lesson also has a page on the website.</summary>
    public bool PublishToWeb { get; set; }

    /// <summary>The recording that drives the animation, when one has been attached.</summary>
    public NarrationDetail? Narration { get; set; }

    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Vendor { get; set; } = "";
    public string VendorLabel { get; set; } = "";
    public string Product { get; set; } = "";
    public string Title { get; set; } = "";
    public string PublicDescription { get; set; } = "";
    public string PrivateInstructions { get; set; } = "";
    public string RevisionInstructions { get; set; } = "";
    public DateTime? PublishDate { get; set; }
    public int? DurationSeconds { get; set; }
    public string DurationLabel { get; set; } = "";
    public LessonStatus Status { get; set; }
    public int? MinAppVersion { get; set; }
    public string Template { get; set; } = "";
    public JsonNode? Content { get; set; }
    public List<string> Body { get; set; } = [];
    public FurtherReading? Further { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? GeneratedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public int Version { get; set; }
    public string GenerationError { get; set; } = "";
    public string ClaimedBy { get; set; } = "";
    public DateTime? ClaimedAt { get; set; }
    public DateTime? ClaimExpiresAt { get; set; }
    public bool ClaimLapsed { get; set; }
    public List<LessonStatus> AllowedTransitions { get; set; } = [];
    public List<string> ContentProblems { get; set; } = [];
}

public sealed class FurtherReading
{
    public string Label { get; set; } = "";
    public string Url { get; set; } = "";
}

public sealed class InsightPage
{
    public List<Insight> Items { get; set; } = [];
    public long Total { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public InsightSummaryCounts Summary { get; set; } = new();

    public int Pages => PageSize <= 0 ? 1 : (int)Math.Max(1, Math.Ceiling(Total / (double)PageSize));
}

public sealed class InsightSummaryCounts
{
    public long TotalMatching { get; set; }
    public int DistinctVendors { get; set; }
    public Dictionary<string, long> ByStatus { get; set; } = [];
    public long Other { get; set; }

    public long Of(LessonStatus s)
    {
        var key = char.ToLowerInvariant(s.ToString()[0]) + s.ToString()[1..];
        return ByStatus.TryGetValue(key, out var n) ? n : 0;
    }
}

public sealed class TemplateOption
{
    public string Name { get; set; } = "";
    public string Summary { get; set; } = "";
}

public sealed class StatusOption
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
}

public sealed class InsightRevision
{
    public string Id { get; set; } = "";
    public string InsightId { get; set; } = "";
    public int Revision { get; set; }
    public string Template { get; set; } = "";
    public JsonNode? Content { get; set; }
    public List<string> Body { get; set; } = [];
    public FurtherReading? Further { get; set; }
    public string RevisionInstructions { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

/// <summary>The lesson list's filter, carried in the query string.</summary>
public sealed class InsightFilter
{
    public string? Vendor { get; set; }
    public string? Product { get; set; }
    public string? Status { get; set; }
    public DateOnly? Date { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public string? Sort { get; set; }
    public bool Descending { get; set; }

    public bool Any =>
        !string.IsNullOrWhiteSpace(Vendor) || !string.IsNullOrWhiteSpace(Product) ||
        !string.IsNullOrWhiteSpace(Status) || Date is not null || !string.IsNullOrWhiteSpace(Search);

    public Dictionary<string, string> ToQuery(int? page = null)
    {
        var q = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(Vendor)) q["vendor"] = Vendor!;
        if (!string.IsNullOrWhiteSpace(Product)) q["product"] = Product!;
        if (!string.IsNullOrWhiteSpace(Status)) q["status"] = Status!;
        if (Date is { } d) q["date"] = d.ToString("yyyy-MM-dd");
        if (!string.IsNullOrWhiteSpace(Search)) q["search"] = Search!;
        if (!string.IsNullOrWhiteSpace(Sort)) q["sort"] = Sort!;
        if (Descending) q["descending"] = "true";
        var p = page ?? Page;
        if (p > 1) q["page"] = p.ToString();
        return q;
    }
}

public sealed class InsightListViewModel
{
    public InsightPage Page { get; set; } = new();
    public InsightFilter Filter { get; set; } = new();
    public List<Vendor> Vendors { get; set; } = [];
    public List<StatusOption> Statuses { get; set; } = [];
    public List<string> Products { get; set; } = [];
    public string? Error { get; set; }
}

/// <summary>The lesson editor. One form behind five tabs.</summary>
/// <summary>What the API gives back for a lesson's recording.</summary>
public sealed class NarrationDetail
{
    public string Url { get; set; } = "";
    public double DurationSeconds { get; set; }
    public List<NarrationAnchorDetail> Anchors { get; set; } = [];
}

public sealed class NarrationAnchorDetail
{
    public double Audio { get; set; }
    public double Animation { get; set; }
}

public sealed class InsightForm : IValidatableObject
{
    public string? Id { get; set; }

    /// <summary>The version loaded, sent back so a stale save is refused.</summary>
    public int Version { get; set; }

    [Required(ErrorMessage = "Choose a vendor.")]
    public string Vendor { get; set; } = "";

    [StringLength(80)]
    public string? Product { get; set; }

    [Required(ErrorMessage = "Give the lesson a title.")]
    [StringLength(160)]
    public string Title { get; set; } = "";

    [StringLength(80)]
    [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$",
        ErrorMessage = "A slug is lower-case letters, digits and single hyphens, e.g. f5-oneconnect.")]
    public string? Slug { get; set; }

    [StringLength(600)]
    [Display(Name = "Public description")]
    public string? PublicDescription { get; set; }

    [StringLength(12000)]
    [Display(Name = "Private instructions")]
    public string? PrivateInstructions { get; set; }

    [Range(10, 600, ErrorMessage = "A lesson runs between 10 and 600 seconds.")]
    [Display(Name = "Target duration")]
    public int? DurationSeconds { get; set; }

    [Range(1, 1000)]
    [Display(Name = "Minimum app version")]
    public int? MinAppVersion { get; set; }

    public string? Template { get; set; }

    /// <summary>The animation JSON as typed. Kept as text so a syntax error is still editable.</summary>
    public string? ContentJson { get; set; }

    /// <summary>One teaching paragraph per line of the editor, blank lines separating them.</summary>
    public List<string> Body { get; set; } = [];

    public string? FurtherLabel { get; set; }
    public string? FurtherUrl { get; set; }

    /// <summary>
    /// Whether this lesson also gets a page on the website, linked from the app beneath the
    /// further reading. A checkbox and not a URL: the address is built from the slug, so there
    /// is no second copy of it to fall out of step.
    /// </summary>
    public bool PublishToWeb { get; set; }

    public DateTime? PublishDate { get; set; }

    // ---- read-only, for the Publishing tab ----
    public LessonStatus Status { get; set; }
    public string RevisionInstructions { get; set; } = "";
    public string GenerationError { get; set; } = "";
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? GeneratedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string ClaimedBy { get; set; } = "";
    public DateTime? ClaimExpiresAt { get; set; }
    public bool ClaimLapsed { get; set; }
    public List<LessonStatus> AllowedTransitions { get; set; } = [];
    public List<string> ContentProblems { get; set; } = [];

    public bool IsNew => string.IsNullOrEmpty(Id);
    public bool Can(LessonStatus s) => AllowedTransitions.Contains(s);

    public IEnumerable<ValidationResult> Validate(ValidationContext _)
    {
        var jsonFault = JsonFault();
        if (jsonFault is not null)
            yield return new($"The animation JSON will not parse: {jsonFault}", [nameof(ContentJson)]);

        if (!string.IsNullOrWhiteSpace(FurtherUrl) && string.IsNullOrWhiteSpace(FurtherLabel))
            yield return new("Give the further reading a label.", [nameof(FurtherLabel)]);

        if (!string.IsNullOrWhiteSpace(FurtherLabel) && string.IsNullOrWhiteSpace(FurtherUrl))
            yield return new("Give the further reading a URL.", [nameof(FurtherUrl)]);
    }

    /// <summary>The parser's complaint, or null when the JSON is fine or absent.</summary>
    private string? JsonFault()
    {
        if (string.IsNullOrWhiteSpace(ContentJson)) return null;
        try { JsonNode.Parse(ContentJson); return null; }
        catch (System.Text.Json.JsonException e) { return e.Message; }
    }

    public static InsightForm From(InsightDetail d) => new()
    {
        Id = d.Id,
        Version = d.Version,
        Vendor = d.Vendor,
        Product = d.Product,
        Title = d.Title,
        Slug = d.Slug,
        PublicDescription = d.PublicDescription,
        PrivateInstructions = d.PrivateInstructions,
        DurationSeconds = d.DurationSeconds,
        MinAppVersion = d.MinAppVersion,
        Template = d.Template,
        ContentJson = d.Content?.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }),
        Body = d.Body,
        FurtherLabel = d.Further?.Label,
        FurtherUrl = d.Further?.Url,
        PublishToWeb = d.PublishToWeb,
        NarrationUrl = d.Narration?.Url,
        NarrationDuration = d.Narration?.DurationSeconds ?? 0,
        AnchorAudio = [.. (d.Narration?.Anchors ?? []).Select(a => a.Audio)],
        AnchorAnimation = [.. (d.Narration?.Anchors ?? []).Select(a => a.Animation)],
        PublishDate = d.PublishDate,
        Status = d.Status,
        RevisionInstructions = d.RevisionInstructions,
        GenerationError = d.GenerationError,
        CreatedAt = d.CreatedAt,
        UpdatedAt = d.UpdatedAt,
        GeneratedAt = d.GeneratedAt,
        ReviewedAt = d.ReviewedAt,
        ApprovedAt = d.ApprovedAt,
        ClaimedBy = d.ClaimedBy,
        ClaimExpiresAt = d.ClaimExpiresAt,
        ClaimLapsed = d.ClaimLapsed,
        AllowedTransitions = d.AllowedTransitions,
        ContentProblems = d.ContentProblems
    };

    /// <summary>What goes to the API. Blank paragraphs are dropped.</summary>
    /// <summary>
    /// The recording that drives the animation, and the pairs that tie the two clocks together.
    ///
    /// <para>
    /// An anchor says "at this second of the recording, the animation is at this second". The
    /// player walks between them, so the diagram waits while the narrator dwells and catches up
    /// when they move on. Everything before the first anchor is the introduction: the diagram
    /// holds at its first frame while the narrator talks over it.
    /// </para>
    /// </summary>
    [Url(ErrorMessage = "The narration URL does not look like an address.")]
    public string? NarrationUrl { get; set; }

    [Range(0, 36000, ErrorMessage = "The recording's length must be a number of seconds.")]
    public double NarrationDuration { get; set; }

    /// <summary>Paired by position: AnchorAudio[i] goes with AnchorAnimation[i].</summary>
    public List<double> AnchorAudio { get; set; } = [];
    public List<double> AnchorAnimation { get; set; } = [];

    /// <summary>
    /// The rows the editor shows, dropping the ones nobody filled in.
    ///
    /// <para>
    /// A new row starts at 0 and 0, so leaving one untouched would otherwise store an anchor
    /// pinning the start of the recording to the start of the animation - which is the one
    /// anchor that must not be there, because it makes the diagram creep through the spoken
    /// introduction instead of holding still. The player pins the start itself, so an explicit
    /// 0,0 is never needed. Duplicates go too: two identical anchors say nothing twice.
    /// </para>
    /// </summary>
    public IEnumerable<(double Audio, double Animation)> Anchors()
    {
        var seen = new HashSet<(double, double)>();
        for (var i = 0; i < AnchorAudio.Count && i < AnchorAnimation.Count; i++)
        {
            var pair = (AnchorAudio[i], AnchorAnimation[i]);
            if (pair is (0, 0)) continue;
            if (!seen.Add(pair)) continue;
            yield return pair;
        }
    }

    public object ToRequest() => new
    {
        Vendor,
        Product,
        Title,
        Slug = string.IsNullOrWhiteSpace(Slug) ? null : Slug,
        PublicDescription,
        PrivateInstructions,
        PublishDate,
        DurationSeconds,
        MinAppVersion,
        Template,
        Content = string.IsNullOrWhiteSpace(ContentJson) ? null : JsonNode.Parse(ContentJson),
        Body = Body.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToList(),
        Further = string.IsNullOrWhiteSpace(FurtherUrl) ? null
            : new { Label = FurtherLabel ?? "", Url = FurtherUrl },
        publishToWeb = PublishToWeb,

        // Null leaves any existing recording alone; an empty URL clears it. The API sorts the
        // anchors, so they can be typed in any order.
        Narration = string.IsNullOrWhiteSpace(NarrationUrl)
            ? new { Url = "", DurationSeconds = 0d, Anchors = new List<object>() }
            : new
            {
                Url = NarrationUrl.Trim(),
                DurationSeconds = NarrationDuration,
                Anchors = Anchors().Select(a => (object)new { a.Audio, a.Animation }).ToList()
            },
        Version = IsNew ? (int?)null : Version
    };
}

public sealed class InsightEditorViewModel
{
    public InsightForm Form { get; set; } = new();
    public List<Vendor> Vendors { get; set; } = [];
    public List<TemplateOption> Templates { get; set; } = [];
    public List<InsightRevision> Revisions { get; set; } = [];

    /// <summary>Which tab to open on, so a failed save returns to where the mistake is.</summary>
    public string Tab { get; set; } = "general";
}

/// <summary>What the API says about a piece of animation content.</summary>
public sealed class ValidationReport
{
    public bool Valid { get; set; }
    public string Template { get; set; } = "";
    public List<ValidationProblem> Problems { get; set; } = [];
}

public sealed class ValidationProblem
{
    public string Path { get; set; } = "";
    public string Message { get; set; } = "";
}
