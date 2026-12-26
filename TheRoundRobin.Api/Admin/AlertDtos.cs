using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TheRoundRobin.Api.Admin;

/// <summary>An alert as the administration API returns it.</summary>
public sealed class AlertResponse
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("slug")] public string Slug { get; set; } = "";
    [JsonPropertyName("type")] public AlertType Type { get; set; }
    [JsonPropertyName("severity")] public AlertSeverity? Severity { get; set; }
    [JsonPropertyName("organisation")] public string Organisation { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("summary")] public string Summary { get; set; } = "";
    [JsonPropertyName("allVendors")] public bool AllVendors { get; set; }
    [JsonPropertyName("vendors")] public List<string> Vendors { get; set; } = [];
    [JsonPropertyName("status")] public AlertStatus Status { get; set; }
    [JsonPropertyName("sendPush")] public bool SendPush { get; set; }
    [JsonPropertyName("publishedAt")] public DateTime? PublishedAt { get; set; }
    [JsonPropertyName("expiresAt")] public DateTime? ExpiresAt { get; set; }
    [JsonPropertyName("createdAt")] public DateTime? CreatedAt { get; set; }
    [JsonPropertyName("updatedAt")] public DateTime? UpdatedAt { get; set; }
    [JsonPropertyName("detail")] public AlertDetailDto? Detail { get; set; }

    /// <summary>True when this document predates vendor targeting, so it is read as global.</summary>
    [JsonPropertyName("legacyTargeting")] public bool LegacyTargeting { get; set; }
}

/// <summary>A page of alerts, with the count the filter matched.</summary>
public sealed class AlertPage
{
    [JsonPropertyName("items")] public List<AlertResponse> Items { get; set; } = [];
    [JsonPropertyName("total")] public long Total { get; set; }
    [JsonPropertyName("page")] public int Page { get; set; }
    [JsonPropertyName("pageSize")] public int PageSize { get; set; }
}

public sealed class AlertDetailDto
{
    [JsonPropertyName("published")] public string? Published { get; set; }
    [JsonPropertyName("facts")] public List<AlertFactDto> Facts { get; set; } = [];
    [JsonPropertyName("sections")] public List<AlertSectionDto> Sections { get; set; } = [];
    [JsonPropertyName("sources")] public List<string> Sources { get; set; } = [];
}

public sealed class AlertFactDto
{
    [Required(ErrorMessage = "A fact needs a label.")]
    [StringLength(80, ErrorMessage = "A fact label is at most 80 characters.")]
    [JsonPropertyName("label")] public string Label { get; set; } = "";

    [Required(ErrorMessage = "A fact needs a value.")]
    [StringLength(400, ErrorMessage = "A fact value is at most 400 characters.")]
    [JsonPropertyName("value")] public string Value { get; set; } = "";

    /// <summary>Monospaced in the app. For CVE numbers, versions and the like.</summary>
    [JsonPropertyName("mono")] public bool Mono { get; set; }
}

public sealed class AlertSectionDto
{
    [Required(ErrorMessage = "A section needs a heading.")]
    [StringLength(120, ErrorMessage = "A section heading is at most 120 characters.")]
    [JsonPropertyName("title")] public string Title { get; set; } = "";

    [StringLength(4000, ErrorMessage = "Section text is at most 4000 characters.")]
    [JsonPropertyName("text")] public string? Text { get; set; }

    /// <summary>A numbered list. When it has entries the section is a list and text is ignored.</summary>
    [JsonPropertyName("steps")] public List<string> Steps { get; set; } = [];
}

/// <summary>
/// The editable fields of an alert. The id, slug, createdAt and updatedAt are not among them: the
/// server owns all four.
/// </summary>
public sealed class AlertRequest : IValidatableObject
{
    [JsonPropertyName("type")] public AlertType Type { get; set; }

    [JsonPropertyName("severity")] public AlertSeverity? Severity { get; set; }

    [Required(ErrorMessage = "An organisation is required.")]
    [StringLength(120, ErrorMessage = "An organisation is at most 120 characters.")]
    [JsonPropertyName("organisation")] public string Organisation { get; set; } = "";

    [Required(ErrorMessage = "A title is required.")]
    [StringLength(200, ErrorMessage = "A title is at most 200 characters.")]
    [JsonPropertyName("title")] public string Title { get; set; } = "";

    [Required(ErrorMessage = "A summary is required.")]
    [StringLength(600, ErrorMessage = "A summary is at most 600 characters.")]
    [JsonPropertyName("summary")] public string Summary { get; set; } = "";

    [JsonPropertyName("allVendors")] public bool AllVendors { get; set; }

    [JsonPropertyName("vendors")] public List<string> Vendors { get; set; } = [];

    [JsonPropertyName("status")] public AlertStatus Status { get; set; }

    [JsonPropertyName("sendPush")] public bool SendPush { get; set; }

    [JsonPropertyName("publishedAt")] public DateTime? PublishedAt { get; set; }
    [JsonPropertyName("expiresAt")] public DateTime? ExpiresAt { get; set; }

    [JsonPropertyName("detail")] public AlertDetailDto? Detail { get; set; }

    /// <summary>
    /// The rules that span more than one field. Vendor slugs are checked against the catalogue in
    /// the store, which is the only place that knows it.
    /// </summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext _)
    {
        if (Type == AlertType.Security && Severity is null)
            yield return new ValidationResult("A security alert needs a severity.", [nameof(Severity)]);

        if (AllVendors && Vendors.Count > 0)
            yield return new ValidationResult(
                "An alert for all vendors cannot also name individual vendors.", [nameof(Vendors)]);

        if (!AllVendors && Vendors.Count == 0)
            yield return new ValidationResult(
                "Choose at least one vendor, or send it to all vendors.", [nameof(Vendors)]);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var slug in Vendors)
            if (!seen.Add(slug.Trim()))
                yield return new ValidationResult($"\"{slug}\" is listed more than once.", [nameof(Vendors)]);

        if (Status is AlertStatus.Scheduled or AlertStatus.Published && PublishedAt is null)
            yield return new ValidationResult(
                "A publication date is required to schedule or publish.", [nameof(PublishedAt)]);

        if (Status == AlertStatus.Scheduled && PublishedAt is { } when && when <= DateTime.UtcNow)
            yield return new ValidationResult(
                "A scheduled alert must be dated in the future. Use Publish now instead.", [nameof(PublishedAt)]);

        if (ExpiresAt is { } ends)
        {
            if (PublishedAt is { } starts && ends <= starts)
                yield return new ValidationResult(
                    "The expiry must be after the publication date.", [nameof(ExpiresAt)]);

            if (Status == AlertStatus.Published && ends <= DateTime.UtcNow)
                yield return new ValidationResult(
                    "That expiry is in the past, so the alert would never be seen.", [nameof(ExpiresAt)]);
        }

        foreach (var section in Detail?.Sections ?? [])
            if (string.IsNullOrWhiteSpace(section.Text) && section.Steps.All(string.IsNullOrWhiteSpace))
                yield return new ValidationResult(
                    $"Section \"{section.Title}\" needs either text or at least one step.", [nameof(Detail)]);
    }
}

/// <summary>What a write attempt ended as.</summary>
public enum AlertWriteStatus { Ok, NotFound, UnknownVendor, DeleteNeedsDraft }

public sealed record AlertWriteResult(AlertWriteStatus Status, AlertResponse? Value, string? Message)
{
    public static AlertWriteResult Ok(AlertResponse value) => new(AlertWriteStatus.Ok, value, null);
    public static AlertWriteResult NotFound() => new(AlertWriteStatus.NotFound, null, "No alert with that id.");
    public static AlertWriteResult UnknownVendor(string message) => new(AlertWriteStatus.UnknownVendor, null, message);
    public static AlertWriteResult DeleteNeedsDraft(string message) => new(AlertWriteStatus.DeleteNeedsDraft, null, message);
}

/// <summary>The filter behind the list endpoint.</summary>
public sealed class AlertQuery
{
    public string? Search { get; set; }
    public string? Vendor { get; set; }
    public AlertType? Type { get; set; }
    public AlertSeverity? Severity { get; set; }
    public AlertStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}
