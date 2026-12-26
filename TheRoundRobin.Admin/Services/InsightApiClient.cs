using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Services;

/// <summary>Lessons, over the administration API.</summary>
public sealed class InsightApiClient(AdminApiClient api)
{
    private const string Path = "api/admin/insights";

    /// <summary>
    /// The filtered schedule and its counts in one call: the API works both out in a single
    /// aggregation, so the counters cost nothing extra.
    /// </summary>
    public Task<ApiResult<InsightPage>> ScheduleAsync(ScheduleFilter filter, int pageSize, CancellationToken ct)
    {
        var parts = new List<string> { "fromToday=true", $"pageSize={pageSize}" };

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
