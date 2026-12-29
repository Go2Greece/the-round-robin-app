namespace TheRoundRobin.Api.Admin;

/// <summary>
/// Read and write access to one catalogue - rr_products or rr_roles - for the administration
/// endpoints. The phone never calls these and there is no mobile equivalent: which lessons an app
/// is sent is decided on the server, so the app is never told what the products or the roles are.
/// </summary>
public interface ICatalogueStore
{
    /// <summary>What this catalogue is called in a message to a person: "product" or "role".</summary>
    string Noun { get; }

    /// <summary>Every entry, active or not, by sortOrder then name.</summary>
    Task<List<CatalogueResponse>> ListAsync(CancellationToken ct);

    Task<CatalogueResponse?> GetAsync(string id, CancellationToken ct);

    Task<CatalogueWriteResult> CreateAsync(CatalogueRequest input, CancellationToken ct);

    Task<CatalogueWriteResult> UpdateAsync(string id, CatalogueRequest input, CancellationToken ct);

    Task<CatalogueWriteResult> DeleteAsync(string id, CancellationToken ct);

    /// <summary>Makes sure the unique index on slug exists. Safe to call more than once.</summary>
    Task EnsureIndexesAsync(CancellationToken ct);
}

/// <summary>
/// The products catalogue, rr_products. A marker over ICatalogueStore so dependency injection can
/// tell the two catalogues apart; there is one implementation and it is given its collection.
/// </summary>
public interface IProductCatalogueStore : ICatalogueStore;

/// <summary>The roles catalogue, rr_roles. See IProductCatalogueStore.</summary>
public interface IRoleCatalogueStore : ICatalogueStore;
