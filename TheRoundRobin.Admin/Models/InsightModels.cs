namespace TheRoundRobin.Admin.Models;

/// <summary>One lesson, as the administration API returns it.</summary>
public sealed class Insight
{
    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Vendor { get; set; } = "";
    public string VendorLabel { get; set; } = "";
    public string Product { get; set; } = "";
    public string Title { get; set; } = "";
    public DateTime? PublishDate { get; set; }
    public string DurationLabel { get; set; } = "";
    public string Template { get; set; } = "";
    public string Status { get; set; } = "";

    public string VendorName => string.IsNullOrWhiteSpace(VendorLabel) ? Vendor : VendorLabel;
}

/// <summary>Counts over everything the filter matched, worked out before paging.</summary>
public sealed class InsightSummaryCounts
{
    public long TotalMatching { get; set; }
    public int DistinctVendors { get; set; }
    public Dictionary<string, long> ByStatus { get; set; } = [];
    public long Other { get; set; }

    public long Of(string status) => ByStatus.TryGetValue(status, out var n) ? n : 0;
}

public sealed class InsightPage
{
    public List<Insight> Items { get; set; } = [];
    public long Total { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public InsightSummaryCounts Summary { get; set; } = new();
}

/// <summary>A lesson status as the API names it.</summary>
public sealed class LessonStatusOption
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
}

/// <summary>The dashboard's schedule filter, carried in the query string.</summary>
public sealed class ScheduleFilter
{
    public string? Vendor { get; set; }
    public DateOnly? Date { get; set; }
    public string? Status { get; set; }

    public bool Any => !string.IsNullOrWhiteSpace(Vendor) || Date is not null || !string.IsNullOrWhiteSpace(Status);
}
