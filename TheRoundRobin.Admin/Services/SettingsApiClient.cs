using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Services;

/// <summary>The administration settings, over the API. Read and save; there is nothing else.</summary>
public sealed class SettingsApiClient(AdminApiClient api)
{
    private const string Path = "api/admin/settings";

    public Task<ApiResult<AdministrationSettings>> GetAsync(CancellationToken ct) =>
        api.GetAsync<AdministrationSettings>(Path, ct);

    public Task<ApiResult<AdministrationSettings>> SaveAsync(SettingsForm form, CancellationToken ct) =>
        api.PutAsync<AdministrationSettings>(Path, form.ToRequest(), ct);
}
