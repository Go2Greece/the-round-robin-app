using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Services;

/// <summary>
/// rr_templates over the API. Like every other client here it never opens a database
/// connection, and the keys stay server-side.
/// </summary>
public sealed class TemplateAdminApiClient(AdminApiClient api)
{
    private const string Path = "api/admin/templates";

    public Task<ApiResult<List<TemplateSummary>>> ListAsync(CancellationToken ct) =>
        api.GetAsync<List<TemplateSummary>>(Path, ct);

    public Task<ApiResult<TemplateDetail>> GetAsync(string name, CancellationToken ct) =>
        api.GetAsync<TemplateDetail>($"{Path}/{name}", ct);

    public Task<ApiResult<object>> SaveAsync(string name, object body, CancellationToken ct) =>
        api.PutAsync<object>($"{Path}/{name}", body, ct);

    public Task<ApiResult<object>> PublishAsync(string name, CancellationToken ct) =>
        api.PostAsync<object>($"{Path}/{name}/publish", new { }, ct);

    public Task<ApiResult<object>> WithdrawAsync(string name, CancellationToken ct) =>
        api.PostAsync<object>($"{Path}/{name}/withdraw", new { }, ct);
}
