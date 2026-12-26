using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Services;

/// <summary>Lessons, over the administration API.</summary>
public sealed class InsightApiClient(AdminApiClient api)
{
    private const string Path = "api/admin/insights";

    /// <summary>
    /// The lessons and their counts in one call: the API works both out in a single aggregation,
    /// so the counters cost nothing extra.
    ///
    /// A part is added only when the administrator supplied a value, so an empty filter asks for
    /// every lesson, historical dates included.
    /// </summary>
    public Task<ApiResult<InsightPage>> ScheduleAsync(ScheduleFilter filter, int pageSize, CancellationToken ct)
    {
        var parts = new List<string> { $"pageSize={pageSize}" };

        if (!string.IsNullOrWhiteSpace(filter.Vendor))
            parts.Add($"vendor={Uri.EscapeDataString(filter.Vendor)}");
        if (filter.Date is { } day)
            parts.Add($"date={day:yyyy-MM-dd}");
        if (!string.IsNullOrWhiteSpace(filter.Status))
            parts.Add($"status={Uri.EscapeDataString(filter.Status)}");

        return api.GetAsync<InsightPage>($"{Path}?{string.Join("&", parts)}", ct);
    }

    public Task<ApiResult<List<LessonStatusOption>>> StatusesAsync(CancellationToken ct) =>
        api.GetAsync<List<LessonStatusOption>>($"{Path}/statuses", ct);
}
