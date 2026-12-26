using System.Text.Json.Serialization;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// The states a lesson can be in.
///
/// Only two of these are defined anywhere in the solution: database/CONTENT.md says "published"
/// shows in the app and anything else, such as "draft", is hidden. Pending, AwaitingReview,
/// Approved and Scheduled were named for the dashboard counters but no content uses them yet, and
/// nothing in the app or the API treats them differently from any other non-published value.
/// They count as hidden, exactly like draft.
/// </summary>
public enum LessonStatus { Draft, Pending, AwaitingReview, Approved, Scheduled, Published }

public static class LessonStatuses
{
    /// <summary>Stored lower-case. "awaitingReview" is camelCase to match the rest of the documents.</summary>
    public static string Store(LessonStatus value) => value switch
    {
        LessonStatus.AwaitingReview => "awaitingReview",
        _ => char.ToLowerInvariant(value.ToString()[0]) + value.ToString()[1..]
    };

    public static LessonStatus? Read(string? stored) =>
        Enum.TryParse<LessonStatus>(stored?.Trim().Replace("-", ""), ignoreCase: true, out var value)
            ? value : null;

    public static readonly LessonStatus[] All = Enum.GetValues<LessonStatus>();
}

/// <summary>One lesson, as the administration list returns it. Heavy fields are not included.</summary>
public sealed class InsightSummary
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("slug")] public string Slug { get; set; } = "";
    [JsonPropertyName("vendor")] public string Vendor { get; set; } = "";
    [JsonPropertyName("vendorLabel")] public string VendorLabel { get; set; } = "";
    [JsonPropertyName("product")] public string Product { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("publishDate")] public DateTime? PublishDate { get; set; }
    [JsonPropertyName("durationLabel")] public string DurationLabel { get; set; } = "";
    [JsonPropertyName("template")] public string Template { get; set; } = "";

    /// <summary>The raw stored value, so an unrecognised one is shown rather than hidden.</summary>
    [JsonPropertyName("status")] public string Status { get; set; } = "";
}

/// <summary>
/// Counts over the whole matching set, before paging. Worked out in the same aggregation as the
/// page itself, so one request answers both.
/// </summary>
public sealed class InsightSummaryCounts
{
    [JsonPropertyName("totalMatching")] public long TotalMatching { get; set; }
    [JsonPropertyName("distinctVendors")] public int DistinctVendors { get; set; }

    /// <summary>Every status, including the ones with no matches, which report zero.</summary>
    [JsonPropertyName("byStatus")] public Dictionary<string, long> ByStatus { get; set; } = [];

    /// <summary>Stored values that are not one of the known statuses, if any turn up.</summary>
    [JsonPropertyName("other")] public long Other { get; set; }
}

public sealed class InsightPage
{
    [JsonPropertyName("items")] public List<InsightSummary> Items { get; set; } = [];
    [JsonPropertyName("total")] public long Total { get; set; }
    [JsonPropertyName("page")] public int Page { get; set; }
    [JsonPropertyName("pageSize")] public int PageSize { get; set; }
    [JsonPropertyName("summary")] public InsightSummaryCounts Summary { get; set; } = new();
}

/// <summary>The dashboard's filter. Every part is optional and they combine with AND.</summary>
public sealed class InsightQuery
{
    public string? Vendor { get; set; }

    /// <summary>A whole calendar day in UTC, whatever time of day a lesson is stamped with.</summary>
    public DateOnly? Date { get; set; }

    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;

    /// <summary>Upcoming only: from today onwards, for the dashboard's schedule panel.</summary>
    public bool FromToday { get; set; }
}
