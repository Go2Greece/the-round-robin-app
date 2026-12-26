using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Services;

/// <summary>Legal documents, over the API. Read and update only, matching the endpoints.</summary>
public sealed class LegalDocumentApiClient(AdminApiClient api)
{
    private const string Path = "api/admin/legal-documents";

    public Task<ApiResult<List<LegalDocument>>> ListAsync(CancellationToken ct) =>
        api.GetAsync<List<LegalDocument>>(Path, ct);

    public Task<ApiResult<LegalDocument>> GetAsync(string id, CancellationToken ct) =>
        api.GetAsync<LegalDocument>($"{Path}/{Uri.EscapeDataString(id)}", ct);

    public Task<ApiResult<LegalDocument>> UpdateAsync(string id, LegalDocumentForm form, CancellationToken ct) =>
        api.PutAsync<LegalDocument>($"{Path}/{Uri.EscapeDataString(id)}", form.ToRequest(), ct);
}
