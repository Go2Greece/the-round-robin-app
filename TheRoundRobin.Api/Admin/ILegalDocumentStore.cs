namespace TheRoundRobin.Api.Admin;

/// <summary>
/// rr_legal_documents. Read and update only: this interface has no create and no delete, so the
/// endpoints cannot grow them by accident. Nothing here ever upserts.
/// </summary>
public interface ILegalDocumentStore
{
    Task<List<LegalDocumentResponse>> ListAsync(CancellationToken ct);
    Task<LegalDocumentResponse?> GetAsync(string id, CancellationToken ct);

    /// <summary>Null when there is no document with that id. Never creates one.</summary>
    Task<LegalDocumentResponse?> UpdateAsync(string id, LegalDocumentRequest input, CancellationToken ct);
}
