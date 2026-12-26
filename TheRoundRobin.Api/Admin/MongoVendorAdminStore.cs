using MongoDB.Bson;
using MongoDB.Driver;

namespace TheRoundRobin.Api.Admin;

/// <summary>Reads and writes rr_vendors. The only file that changes a vendor.</summary>
public sealed class MongoVendorAdminStore(MongoConnection mongo, ILogger<MongoVendorAdminStore> log)
    : IVendorAdminStore
{
    private IMongoCollection<VendorDocument> Vendors => mongo.Collection<VendorDocument>("vendors");
    private IMongoCollection<BsonDocument> Insights => mongo.Collection<BsonDocument>("insights");

    private static readonly FilterDefinitionBuilder<VendorDocument> F = Builders<VendorDocument>.Filter;

    public async Task EnsureIndexesAsync(CancellationToken ct)
    {
        var index = new CreateIndexModel<VendorDocument>(
            Builders<VendorDocument>.IndexKeys.Ascending(v => v.Slug),
            new CreateIndexOptions { Unique = true, Name = "rr_vendors_slug_unique" });

        try
        {
            await Vendors.Indexes.CreateOneAsync(index, cancellationToken: ct);
        }
        catch (MongoCommandException e)
        {
            // Duplicate slugs already in the collection, or an index of the same name with other
            // options. Worth knowing about, but not worth refusing to start over.
            log.LogWarning(e, "Could not create the unique index on rr_vendors.slug.");
        }
    }

    public async Task<List<VendorResponse>> ListAsync(CancellationToken ct)
    {
        var docs = await Vendors.Find(FilterDefinition<VendorDocument>.Empty)
            .Sort(Builders<VendorDocument>.Sort.Ascending(v => v.SortOrder).Ascending(v => v.Name))
            .ToListAsync(ct);

        return docs.Select(Map).ToList();
    }

    public async Task<VendorResponse?> GetAsync(string id, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return null;
        var doc = await Vendors.Find(F.Eq(v => v.Id, oid)).FirstOrDefaultAsync(ct);
        return doc is null ? null : Map(doc);
    }

    public async Task<VendorWriteResult> CreateAsync(VendorRequest input, CancellationToken ct)
    {
        var slug = input.Slug.Trim().ToLowerInvariant();

        if (await Vendors.Find(F.Eq(v => v.Slug, slug)).AnyAsync(ct))
            return VendorWriteResult.Taken(slug);

        var doc = new VendorDocument
        {
            Id = ObjectId.GenerateNewId(),       // the server decides the id, never the caller
            Slug = slug,
            Name = input.Name.Trim(),
            Label = input.Label.Trim(),
            SortOrder = input.SortOrder,
            Active = input.Active,
            PublicDescription = Trimmed(input.PublicDescription),
            PrivateDescription = Trimmed(input.PrivateDescription),
            UpdatedAt = DateTime.UtcNow
        };

        try
        {
            await Vendors.InsertOneAsync(doc, cancellationToken: ct);
        }
        catch (MongoWriteException e) when (e.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            // Two creates raced. The unique index is the real guard; this turns it into a 409.
            return VendorWriteResult.Taken(slug);
        }

        return VendorWriteResult.Done(Map(doc));
    }

    public async Task<VendorWriteResult> UpdateAsync(string id, VendorRequest input, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return VendorWriteResult.Missing();

        var existing = await Vendors.Find(F.Eq(v => v.Id, oid)).FirstOrDefaultAsync(ct);
        if (existing is null) return VendorWriteResult.Missing();

        var slug = input.Slug.Trim().ToLowerInvariant();

        if (slug != existing.Slug)
        {
            if (await Vendors.Find(F.Eq(v => v.Slug, slug) & F.Ne(v => v.Id, oid)).AnyAsync(ct))
                return VendorWriteResult.Taken(slug);

            // Insights point at a vendor by its slug, so changing it would strand them.
            var orphaned = await CountInsightsAsync(existing.Slug, ct);
            if (orphaned > 0)
                return VendorWriteResult.Orphans(
                    $"The slug cannot change: {orphaned} insight{(orphaned == 1 ? "" : "s")} still refer to \"{existing.Slug}\".");
        }

        // $set of the named fields only, so anything else on the document is preserved.
        var update = Builders<VendorDocument>.Update
            .Set(v => v.Slug, slug)
            .Set(v => v.Name, input.Name.Trim())
            .Set(v => v.Label, input.Label.Trim())
            .Set(v => v.SortOrder, input.SortOrder)
            .Set(v => v.Active, input.Active)
            .Set(v => v.PublicDescription, Trimmed(input.PublicDescription))
            .Set(v => v.PrivateDescription, Trimmed(input.PrivateDescription))
            .Set(v => v.UpdatedAt, DateTime.UtcNow);

        try
        {
            var saved = await Vendors.FindOneAndUpdateAsync(
                F.Eq(v => v.Id, oid), update,
                new FindOneAndUpdateOptions<VendorDocument> { ReturnDocument = ReturnDocument.After },
                ct);

            return saved is null ? VendorWriteResult.Missing() : VendorWriteResult.Done(Map(saved));
        }
        catch (MongoCommandException e) when (e.Code == 11000)
        {
            return VendorWriteResult.Taken(slug);
        }
    }

    public async Task<VendorWriteResult> DeleteAsync(string id, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return VendorWriteResult.Missing();

        var existing = await Vendors.Find(F.Eq(v => v.Id, oid)).FirstOrDefaultAsync(ct);
        if (existing is null) return VendorWriteResult.Missing();

        var attached = await CountInsightsAsync(existing.Slug, ct);
        if (attached > 0)
            return VendorWriteResult.Orphans(
                $"\"{existing.Name}\" cannot be deleted: {attached} insight{(attached == 1 ? "" : "s")} still belong to it. " +
                "Make the vendor inactive instead, or move the insights first.");

        await Vendors.DeleteOneAsync(F.Eq(v => v.Id, oid), ct);
        return VendorWriteResult.Done(Map(existing));
    }

    private Task<long> CountInsightsAsync(string vendorSlug, CancellationToken ct) =>
        Insights.CountDocumentsAsync(Builders<BsonDocument>.Filter.Eq("vendor", vendorSlug), cancellationToken: ct);

    private static VendorResponse Map(VendorDocument d) => new()
    {
        Id = d.Id.ToString(),
        Slug = d.Slug,
        Name = d.Name,
        Label = d.Label,
        SortOrder = d.SortOrder,
        Active = d.Active,
        PublicDescription = d.PublicDescription,
        PrivateDescription = d.PrivateDescription,
        UpdatedAt = d.UpdatedAt
    };

    /// <summary>
    /// Null for a blank box rather than "". With [BsonIgnoreIfNull] that means the field is
    /// absent on the document instead of present and empty, which keeps vendors written before
    /// these fields existed indistinguishable from vendors whose boxes were left blank.
    /// </summary>
    private static string? Trimmed(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
