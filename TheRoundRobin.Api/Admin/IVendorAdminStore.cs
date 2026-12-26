namespace TheRoundRobin.Api.Admin;

/// <summary>
/// Read and write access to rr_vendors for the administration endpoints.
/// Separate from IContentStore, which stays read-only and serves the phone.
/// </summary>
public interface IVendorAdminStore
{
    /// <summary>Every vendor, active or not, by sortOrder then name.</summary>
    Task<List<VendorResponse>> ListAsync(CancellationToken ct);

    Task<VendorResponse?> GetAsync(string id, CancellationToken ct);

    Task<VendorWriteResult> CreateAsync(VendorRequest input, CancellationToken ct);

    Task<VendorWriteResult> UpdateAsync(string id, VendorRequest input, CancellationToken ct);

    Task<VendorWriteResult> DeleteAsync(string id, CancellationToken ct);

    /// <summary>Makes sure the unique index on slug exists. Safe to call more than once.</summary>
    Task EnsureIndexesAsync(CancellationToken ct);
}
