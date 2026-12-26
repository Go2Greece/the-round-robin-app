using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Services;

/// <summary>Vendor administration, over the API. The admin site never opens a database connection.</summary>
public sealed class VendorApiClient(AdminApiClient api)
{
    private const string Path = "api/admin/vendors";

    public Task<ApiResult<List<Vendor>>> ListAsync(CancellationToken ct) =>
        api.GetAsync<List<Vendor>>(Path, ct);

    public Task<ApiResult<Vendor>> GetAsync(string id, CancellationToken ct) =>
        api.GetAsync<Vendor>($"{Path}/{Uri.EscapeDataString(id)}", ct);

    public Task<ApiResult<Vendor>> CreateAsync(VendorForm form, CancellationToken ct) =>
        api.PostAsync<Vendor>(Path, form.ToRequest(), ct);

    public Task<ApiResult<Vendor>> UpdateAsync(string id, VendorForm form, CancellationToken ct) =>
        api.PutAsync<Vendor>($"{Path}/{Uri.EscapeDataString(id)}", form.ToRequest(), ct);

    public Task<ApiResult<bool>> DeleteAsync(string id, CancellationToken ct) =>
        api.DeleteAsync($"{Path}/{Uri.EscapeDataString(id)}", ct);
}
