using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Services;

/// <summary>Alerts and news, over the administration API.</summary>
public sealed class AlertApiClient(AdminApiClient api)
{
    private const string Path = "api/admin/alerts";

    public Task<ApiResult<AlertPage>> ListAsync(AlertFilter filter, CancellationToken ct)
    {
        var parts = new List<string>();
        void Add(string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                parts.Add($"{key}={Uri.EscapeDataString(value)}");
        }

        Add("search", filter.Search);
        Add("vendor", filter.Vendor);
        Add("type", filter.Type?.ToString());
        Add("severity", filter.Severity?.ToString());
        Add("status", filter.Status?.ToString());
        Add("page", Math.Max(filter.Page, 1).ToString());
        Add("pageSize", "25");

        return api.GetAsync<AlertPage>($"{Path}?{string.Join("&", parts)}", ct);
    }

    public Task<ApiResult<Alert>> GetAsync(string id, CancellationToken ct) =>
        api.GetAsync<Alert>($"{Path}/{Uri.EscapeDataString(id)}", ct);

    public Task<ApiResult<Alert>> CreateAsync(AlertForm form, CancellationToken ct) =>
        api.PostAsync<Alert>(Path, form.ToRequest(), ct);

    public Task<ApiResult<Alert>> UpdateAsync(string id, AlertForm form, CancellationToken ct) =>
        api.PutAsync<Alert>($"{Path}/{Uri.EscapeDataString(id)}", form.ToRequest(), ct);

    public Task<ApiResult<bool>> DeleteAsync(string id, CancellationToken ct) =>
        api.DeleteAsync($"{Path}/{Uri.EscapeDataString(id)}", ct);
}
