using System.ComponentModel.DataAnnotations;

namespace TheRoundRobin.Admin.Models;

public enum AlertType { Security, News }
public enum AlertSeverity { Critical, High, Medium, Low, Informational }
public enum AlertStatus { Draft, Scheduled, Published, Withdrawn }

/// <summary>An alert as the administration API returns it.</summary>
public sealed class Alert
{
    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public AlertType Type { get; set; }
    public AlertSeverity? Severity { get; set; }
    public string Organisation { get; set; } = "";
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public bool AllVendors { get; set; }
    public List<string> Vendors { get; set; } = [];
    public AlertStatus Status { get; set; }
    public bool SendPush { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public AlertDetail? Detail { get; set; }
    public bool LegacyTargeting { get; set; }

    public bool IsExpired => ExpiresAt is { } e && e <= DateTime.UtcNow;
}

public sealed class AlertPage
{
    public List<Alert> Items { get; set; } = [];
    public long Total { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;

    public int Pages => PageSize <= 0 ? 1 : (int)Math.Max(1, Math.Ceiling(Total / (double)PageSize));
}

public sealed class AlertDetail
{
    public string? Published { get; set; }
    public List<AlertFact> Facts { get; set; } = [];
    public List<AlertSection> Sections { get; set; } = [];
    public List<string> Sources { get; set; } = [];
}

public sealed class AlertFact
{
    [StringLength(80, ErrorMessage = "A fact label is at most 80 characters.")]
    public string Label { get; set; } = "";

    [StringLength(400, ErrorMessage = "A fact value is at most 400 characters.")]
    public string Value { get; set; } = "";

    public bool Mono { get; set; }
}

public sealed class AlertSection
{
    [StringLength(120, ErrorMessage = "A section heading is at most 120 characters.")]
    public string Title { get; set; } = "";

    [StringLength(4000, ErrorMessage = "Section text is at most 4000 characters.")]
    public string? Text { get; set; }

    /// <summary>
    /// The steps as the API sends them. Read only on the way in: the editor works in StepsText.
    /// Without this the list would be dropped on every edit, wiping the steps on save.
    /// </summary>
    public List<string> Steps { get; set; } = [];

    /// <summary>One step per line in the editor; split and trimmed on the way to the API.</summary>
    public string? StepsText { get; set; }

    /// <summary>
    /// The steps to send. The textarea wins whenever the form has been posted, even when it is
    /// empty, because an empty box means the administrator cleared the list.
    /// </summary>
    public List<string> StepLines() =>
        StepsText is null
            ? [.. Steps]
            : StepsText.Replace("\r\n", "\n").Split('\n')
                .Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
}

/// <summary>What the list page is filtered by. Carried in the query string so a view is linkable.</summary>
public sealed class AlertFilter
{
    public string? Search { get; set; }
    public string? Vendor { get; set; }
    public AlertType? Type { get; set; }
    public AlertSeverity? Severity { get; set; }
    public AlertStatus? Status { get; set; }
    public int Page { get; set; } = 1;

    public bool Any => !string.IsNullOrWhiteSpace(Search) || !string.IsNullOrWhiteSpace(Vendor)
                       || Type is not null || Severity is not null || Status is not null;

    public Dictionary<string, string?> ToQuery(int? page = null) => new()
    {
        ["search"] = Search,
        ["vendor"] = Vendor,
        ["type"] = Type?.ToString(),
        ["severity"] = Severity?.ToString(),
        ["status"] = Status?.ToString(),
        ["page"] = (page ?? Page).ToString()
    };
}

/// <summary>The list page: a page of alerts, the filter that produced it, and the vendor catalogue.</summary>
public sealed class AlertListViewModel
{
    public AlertPage Results { get; set; } = new();
    public AlertFilter Filter { get; set; } = new();
    public List<Vendor> Vendors { get; set; } = [];
}

/// <summary>The create and edit form.</summary>
public sealed class AlertForm : IValidatableObject
{
    public string? Id { get; set; }
    public string? Slug { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsNew => string.IsNullOrEmpty(Id);

    [Display(Name = "Alert type")]
    public AlertType Type { get; set; } = AlertType.Security;

    [Display(Name = "Severity")]
    public AlertSeverity? Severity { get; set; } = AlertSeverity.Medium;

    /// <summary>
    /// Which organisation the alert is about, and therefore who receives it. One control, because
    /// these were two: a free-text organisation that the app displayed, and a separate All-vendors
    /// checkbox with a vendor grid that decided the audience. Nothing tied them together, so an
    /// alert could say F5 and go to everybody, and the stored values showed exactly that.
    ///
    /// <para>
    /// "all" is a system option, not a vendor document. Anything else is a vendor slug. "keep"
    /// appears only while editing an alert that already targets several vendors, so that targeting
    /// is not silently discarded by a control that cannot represent it.
    /// </para>
    /// </summary>
    [Required(ErrorMessage = "Choose the organisation this alert is about.")]
    [Display(Name = "Organisation")]
    public string Audience { get; set; } = AllAudience;

    public const string AllAudience = "all";
    public const string KeepAudience = "keep";

    /// <summary>What a multi-vendor alert already targets, preserved across an edit.</summary>
    public List<string> OriginalVendors { get; set; } = [];

    public bool HasMultiVendorTargeting => OriginalVendors.Count > 1;

    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(200, ErrorMessage = "A title is at most 200 characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Enter a summary.")]
    [StringLength(600, ErrorMessage = "A summary is at most 600 characters.")]
    [Display(Name = "Summary")]
    public string Summary { get; set; } = "";

    [Display(Name = "All vendors")]
    public bool AllVendors { get; set; }

    [Display(Name = "Vendors")]
    public List<string> Vendors { get; set; } = [];

    public AlertStatus Status { get; set; } = AlertStatus.Draft;

    [Display(Name = "Send a push notification")]
    public bool SendPush { get; set; }

    [Display(Name = "Publication date and time (UTC)")]
    public DateTime? PublishedAt { get; set; }

    [Display(Name = "Expiry date and time (UTC)")]
    public DateTime? ExpiresAt { get; set; }

    [Display(Name = "Published line")]
    [StringLength(80, ErrorMessage = "The published line is at most 80 characters.")]
    public string? DetailPublished { get; set; }

    public List<AlertFact> Facts { get; set; } = [];
    public List<AlertSection> Sections { get; set; } = [];

    /// <summary>One source per line.</summary>
    [Display(Name = "Authoritative sources")]
    public string? SourcesText { get; set; }

    /// <summary>Which button was pressed: draft, schedule, publish or withdraw.</summary>
    public string Action { get; set; } = "draft";

    /// <summary>The catalogue, for the checkboxes. Not posted back.</summary>
    public List<Vendor> Catalogue { get; set; } = [];

    public List<string> SourceLines() =>
        (SourcesText ?? "").Replace("\r\n", "\n").Split('\n')
            .Select(x => x.Trim()).Where(x => x.Length > 0).ToList();

    public IEnumerable<ValidationResult> Validate(ValidationContext _)
    {
        if (Type == AlertType.Security && Severity is null)
            yield return new ValidationResult("A security alert needs a severity.", [nameof(Severity)]);

        // The organisation and the audience are the same choice now, so they cannot contradict
        // each other. Whether the chosen slug is a real vendor is checked in the controller, which
        // is where the catalogue is fetched: it is not posted with the form, so a check here would
        // compare against an empty list and refuse every vendor.
        if (string.IsNullOrWhiteSpace(Audience))
            yield return new ValidationResult(
                "Choose the organisation this alert is about.", [nameof(Audience)]);

        var wanted = TargetStatus();

        if (wanted is AlertStatus.Scheduled or AlertStatus.Published && PublishedAt is null)
            yield return new ValidationResult(
                "Set a publication date and time first.", [nameof(PublishedAt)]);

        if (wanted == AlertStatus.Scheduled && PublishedAt is { } when && when.ToUniversalTime() <= DateTime.UtcNow)
            yield return new ValidationResult(
                "A scheduled alert must be dated in the future. Use Publish now instead.", [nameof(PublishedAt)]);

        if (ExpiresAt is { } ends && PublishedAt is { } starts && ends <= starts)
            yield return new ValidationResult(
                "The expiry must be after the publication date.", [nameof(ExpiresAt)]);

        foreach (var section in Sections)
            if (!string.IsNullOrWhiteSpace(section.Title)
                && string.IsNullOrWhiteSpace(section.Text) && section.StepLines().Count == 0)
                yield return new ValidationResult(
                    $"Section \"{section.Title}\" needs either text or at least one step.", [nameof(Sections)]);
    }

    /// <summary>The status the pressed button asks for.</summary>
    public AlertStatus TargetStatus() => Action switch
    {
        "publish" => AlertStatus.Published,
        "schedule" => AlertStatus.Scheduled,
        "withdraw" => AlertStatus.Withdrawn,
        _ => AlertStatus.Draft
    };

    public static AlertForm From(Alert a) => new()
    {
        Id = a.Id, Slug = a.Slug, CreatedAt = a.CreatedAt, UpdatedAt = a.UpdatedAt,
        Type = a.Type, Severity = a.Severity,
        Title = a.Title, Summary = a.Summary,
        // An alert with no targeting at all predates these fields and was global, which is how
        // every alert behaved before, so it reads as All rather than as nothing.
        Audience = a.AllVendors || a.Vendors.Count == 0 ? AllAudience
                 : a.Vendors.Count == 1 ? a.Vendors[0]
                 : KeepAudience,
        OriginalVendors = [.. a.Vendors],
        AllVendors = a.AllVendors, Vendors = [.. a.Vendors], Status = a.Status, SendPush = a.SendPush,
        PublishedAt = a.PublishedAt, ExpiresAt = a.ExpiresAt,
        DetailPublished = a.Detail?.Published,
        Facts = a.Detail?.Facts ?? [],
        Sections = (a.Detail?.Sections ?? []).Select(s => new AlertSection
        { Title = s.Title, Text = s.Text, StepsText = string.Join("\n", s.Steps) }).ToList(),
        SourcesText = string.Join("\n", a.Detail?.Sources ?? []),
        Action = a.Status switch
        {
            AlertStatus.Published => "publish",
            AlertStatus.Scheduled => "schedule",
            AlertStatus.Withdrawn => "withdraw",
            _ => "draft"
        }
    };

    /// <summary>True when this alert reaches every subscriber, whatever vendors they follow.</summary>
    public bool TargetAllVendors() => Audience == AllAudience;

    /// <summary>
    /// The vendor slugs that decide who is eligible. Empty for All, which the API reads together
    /// with allVendors. Existing multi-vendor targeting survives an edit untouched.
    /// </summary>
    public List<string> TargetVendors() =>
        Audience == AllAudience ? []
        : Audience == KeepAudience ? [.. OriginalVendors]
        : [Audience];

    /// <summary>
    /// What the app shows as the organisation chip. Derived from the same choice that decides the
    /// audience, so the label and the targeting cannot disagree: it is the vendor's own name, not
    /// a product, which is how "F5 BIG-IP" came to be stored as an organisation.
    /// </summary>
    public string OrganisationLabel()
    {
        if (Audience == AllAudience) return "All vendors";
        if (Audience == KeepAudience)
            return string.Join(", ", OriginalVendors.Select(NameFor));
        return NameFor(Audience);
    }

    private string NameFor(string slug) =>
        Catalogue.FirstOrDefault(v => v.Slug == slug)?.Name ?? slug;

    /// <summary>The body the API expects. The server owns the id, slug, createdAt and updatedAt.</summary>
    public object ToRequest() => new
    {
        type = Type.ToString(),
        severity = Type == AlertType.Security ? Severity?.ToString() : null,
        organisation = OrganisationLabel(),
        title = Title.Trim(),
        summary = Summary.Trim(),
        allVendors = TargetAllVendors(),
        vendors = TargetVendors(),
        status = TargetStatus().ToString(),
        sendPush = SendPush,
        publishedAt = PublishedAt?.ToUniversalTime(),
        expiresAt = ExpiresAt?.ToUniversalTime(),
        detail = new
        {
            published = DetailPublished?.Trim(),
            facts = Facts.Where(f => !string.IsNullOrWhiteSpace(f.Label) || !string.IsNullOrWhiteSpace(f.Value))
                         .Select(f => new { label = f.Label.Trim(), value = f.Value.Trim(), mono = f.Mono }),
            sections = Sections.Where(s => !string.IsNullOrWhiteSpace(s.Title))
                               .Select(s => new { title = s.Title.Trim(), text = s.Text?.Trim(), steps = s.StepLines() }),
            sources = SourceLines()
        }
    };

    /// <summary>The alert as it would be, for the preview, without saving anything.</summary>
    public Alert ToPreview() => new()
    {
        Id = Id ?? "", Slug = Slug ?? "", Type = Type,
        Severity = Type == AlertType.Security ? Severity : null,
        // The preview shows what would be stored, derived the same way the save derives it.
        Organisation = OrganisationLabel(), Title = Title, Summary = Summary,
        AllVendors = TargetAllVendors(), Vendors = TargetVendors(), Status = TargetStatus(), SendPush = SendPush,
        PublishedAt = PublishedAt, ExpiresAt = ExpiresAt,
        Detail = new AlertDetail
        {
            Published = DetailPublished,
            Facts = Facts.Where(f => !string.IsNullOrWhiteSpace(f.Label)).ToList(),
            Sections = Sections.Where(s => !string.IsNullOrWhiteSpace(s.Title)).ToList(),
            Sources = SourceLines()
        }
    };
}
