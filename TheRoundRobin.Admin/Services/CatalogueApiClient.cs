using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Services;

/// <summary>
/// One catalogue, over the administration API. The admin site never opens a database connection.
/// Products and roles are the same five calls against different paths, so the path is a field and
/// the class is written once.
/// </summary>
public abstract class CatalogueApiClient(AdminApiClient api, string path)
{
    public Task<ApiResult<List<CatalogueItem>>> ListAsync(CancellationToken ct) =>
        api.GetAsync<List<CatalogueItem>>(path, ct);

    public Task<ApiResult<CatalogueItem>> GetAsync(string id, CancellationToken ct) =>
        api.GetAsync<CatalogueItem>($"{path}/{Uri.EscapeDataString(id)}", ct);

    public Task<ApiResult<CatalogueItem>> CreateAsync(CatalogueForm form, CancellationToken ct) =>
        api.PostAsync<CatalogueItem>(path, form.ToRequest(), ct);

    public Task<ApiResult<CatalogueItem>> UpdateAsync(string id, CatalogueForm form, CancellationToken ct) =>
        api.PutAsync<CatalogueItem>($"{path}/{Uri.EscapeDataString(id)}", form.ToRequest(), ct);

    public Task<ApiResult<bool>> DeleteAsync(string id, CancellationToken ct) =>
        api.DeleteAsync($"{path}/{Uri.EscapeDataString(id)}", ct);
}

/// <summary>rr_products, through /api/admin/products.</summary>
public sealed class ProductApiClient(AdminApiClient api) : CatalogueApiClient(api, "api/admin/products");

/// <summary>rr_roles, through /api/admin/roles.</summary>
public sealed class RoleApiClient(AdminApiClient api) : CatalogueApiClient(api, "api/admin/roles");
