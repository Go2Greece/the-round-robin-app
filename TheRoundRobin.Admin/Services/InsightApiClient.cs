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
    public Task<ApiResult<InsightPage>> ScheduleAsync(InsightFilter filter, int pageSize, CancellationToken ct)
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

    public Task<ApiResult<List<StatusOption>>> StatusesAsync(CancellationToken ct) =>
        api.GetAsync<List<StatusOption>>($"{Path}/statuses", ct);

    // ================================================================================
    //  The Lessons module
    // ================================================================================

    /// <summary>
    /// A page of lessons and the counts over everything that matched. A filter part is added only
    /// where the administrator supplied a value, so an empty filter asks for every lesson.
    /// </summary>
    public Task<ApiResult<InsightPage>> ListAsync(InsightFilter filter, int pageSize, CancellationToken ct)
    {
        var parts = new List<string> { $"pageSize={pageSize}", $"page={Math.Max(filter.Page, 1)}" };

        if (!string.IsNullOrWhiteSpace(filter.Vendor)) parts.Add($"vendor={Uri.EscapeDataString(filter.Vendor)}");
        if (!string.IsNullOrWhiteSpace(filter.Product)) parts.Add($"product={Uri.EscapeDataString(filter.Product)}");
        if (!string.IsNullOrWhiteSpace(filter.Status)) parts.Add($"status={Uri.EscapeDataString(filter.Status)}");
        if (filter.Date is { } d) parts.Add($"date={d:yyyy-MM-dd}");
        if (!string.IsNullOrWhiteSpace(filter.Search)) parts.Add($"search={Uri.EscapeDataString(filter.Search)}");
        if (!string.IsNullOrWhiteSpace(filter.Sort)) parts.Add($"sort={Uri.EscapeDataString(filter.Sort)}");
        if (filter.Descending) parts.Add("descending=true");

        return api.GetAsync<InsightPage>($"{Path}?{string.Join("&", parts)}", ct);
    }

    public Task<ApiResult<InsightDetail>> GetAsync(string id, CancellationToken ct) =>
        api.GetAsync<InsightDetail>($"{Path}/{Uri.EscapeDataString(id)}", ct);

    public Task<ApiResult<List<TemplateOption>>> TemplatesAsync(CancellationToken ct) =>
        api.GetAsync<List<TemplateOption>>($"{Path}/templates", ct);

    public Task<ApiResult<List<InsightRevision>>> RevisionsAsync(string id, CancellationToken ct) =>
        api.GetAsync<List<InsightRevision>>($"{Path}/{Uri.EscapeDataString(id)}/revisions", ct);

    public Task<ApiResult<InsightDetail>> CreateAsync(object request, CancellationToken ct) =>
        api.PostAsync<InsightDetail>(Path, request, ct);

    public Task<ApiResult<InsightDetail>> UpdateAsync(string id, object request, CancellationToken ct) =>
        api.PutAsync<InsightDetail>($"{Path}/{Uri.EscapeDataString(id)}", request, ct);

    public Task<ApiResult<bool>> DeleteAsync(string id, CancellationToken ct) =>
        api.DeleteAsync($"{Path}/{Uri.EscapeDataString(id)}", ct);

    /// <summary>One of the workflow moves: submit, approve, request-changes, schedule, publish,
    /// withdraw, retry, duplicate, revert-to-draft.</summary>
    public Task<ApiResult<InsightDetail>> ActionAsync(string id, string action, object body, CancellationToken ct) =>
        api.PostAsync<InsightDetail>($"{Path}/{Uri.EscapeDataString(id)}/{action}", body, ct);

    public Task<ApiResult<ValidationReport>> ValidateAsync(
        string template, System.Text.Json.Nodes.JsonNode? content, CancellationToken ct) =>
        api.PostAsync<ValidationReport>($"{Path}/validate", new { Template = template, Content = content }, ct);
}
