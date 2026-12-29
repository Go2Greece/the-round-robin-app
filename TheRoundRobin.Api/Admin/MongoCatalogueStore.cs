using MongoDB.Bson;
using MongoDB.Driver;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// Reads and writes one catalogue collection. The only file that changes a product or a role.
/// <para>
/// It follows MongoVendorAdminStore deliberately, down to the refusals: a slug that is taken is a
/// 409, and a slug cannot be changed or an entry deleted while lessons still name it. That last
/// guard counts lessons today and will count none, because no lesson carries these fields yet -
/// which is the point of writing it now rather than remembering to add it in the step that does.
/// </para>
/// </summary>
public sealed class MongoCatalogueStore : ICatalogueStore
{
    private readonly MongoConnection _mongo;
    private readonly ILogger _log;
    private readonly string _collection;
    private readonly string _lessonField;

    /// <param name="collection">The unprefixed collection name: "products" or "roles".</param>
    /// <param name="lessonField">
    /// The array on a lesson that names entries of this catalogue: "products" or "roles". Used
    /// only to count what refers to an entry before its slug changes or it is deleted.
    /// </param>
    /// <param name="noun">What one entry is called in a message to a person.</param>
    public MongoCatalogueStore(
        MongoConnection mongo, ILogger log, string collection, string lessonField, string noun)
    {
        _mongo = mongo;
        _log = log;
        _collection = collection;
        _lessonField = lessonField;
        Noun = noun;
    }

    public string Noun { get; }

    private IMongoCollection<CatalogueDocument> Items => _mongo.Collection<CatalogueDocument>(_collection);
    private IMongoCollection<BsonDocument> Insights => _mongo.Collection<BsonDocument>("insights");

    private static readonly FilterDefinitionBuilder<CatalogueDocument> F = Builders<CatalogueDocument>.Filter;

    public async Task EnsureIndexesAsync(CancellationToken ct)
    {
        var index = new CreateIndexModel<CatalogueDocument>(
            Builders<CatalogueDocument>.IndexKeys.Ascending(x => x.Slug),
            new CreateIndexOptions { Unique = true, Name = $"{_mongo.Prefix}{_collection}_slug_unique" });

        try
        {
            await Items.Indexes.CreateOneAsync(index, cancellationToken: ct);
        }
        catch (MongoCommandException e)
        {
            // Duplicate slugs already in the collection, or an index of the same name with other
            // options. Worth knowing about, but not worth refusing to start over.
            _log.LogWarning(e, "Could not create the unique index on {Collection}.slug.",
                _mongo.Prefix + _collection);
        }
    }

    public async Task<List<CatalogueResponse>> ListAsync(CancellationToken ct)
    {
        var docs = await Items.Find(FilterDefinition<CatalogueDocument>.Empty)
            .Sort(Builders<CatalogueDocument>.Sort.Ascending(x => x.SortOrder).Ascending(x => x.Name))
            .ToListAsync(ct);

        var list = new List<CatalogueResponse>(docs.Count);
        foreach (var d in docs) list.Add(await MapAsync(d, ct));
        return list;
    }

    public async Task<CatalogueResponse?> GetAsync(string id, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return null;
        var doc = await Items.Find(F.Eq(x => x.Id, oid)).FirstOrDefaultAsync(ct);
        return doc is null ? null : await MapAsync(doc, ct);
    }

    public async Task<CatalogueWriteResult> CreateAsync(CatalogueRequest input, CancellationToken ct)
    {
        var slug = input.Slug.Trim().ToLowerInvariant();

        if (await Items.Find(F.Eq(x => x.Slug, slug)).AnyAsync(ct))
            return CatalogueWriteResult.Taken(Noun, slug);

        var doc = new CatalogueDocument
        {
            Id = ObjectId.GenerateNewId(),       // the server decides the id, never the caller
            Slug = slug,
            Name = input.Name.Trim(),
            SortOrder = input.SortOrder,
            Active = input.Active,
            Description = Trimmed(input.Description),
            UpdatedAt = DateTime.UtcNow
        };

        try
        {
            await Items.InsertOneAsync(doc, cancellationToken: ct);
        }
        catch (MongoWriteException e) when (e.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            // Two creates raced. The unique index is the real guard; this turns it into a 409.
            return CatalogueWriteResult.Taken(Noun, slug);
        }

        return CatalogueWriteResult.Done(await MapAsync(doc, ct));
    }

    public async Task<CatalogueWriteResult> UpdateAsync(string id, CatalogueRequest input, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return CatalogueWriteResult.Missing(Noun);

        var existing = await Items.Find(F.Eq(x => x.Id, oid)).FirstOrDefaultAsync(ct);
        if (existing is null) return CatalogueWriteResult.Missing(Noun);

        var slug = input.Slug.Trim().ToLowerInvariant();

        if (slug != existing.Slug)
        {
            if (await Items.Find(F.Eq(x => x.Slug, slug) & F.Ne(x => x.Id, oid)).AnyAsync(ct))
                return CatalogueWriteResult.Taken(Noun, slug);

            // Lessons point at a catalogue entry by its slug, so changing it would strand them.
            var orphaned = await CountLessonsAsync(existing.Slug, ct);
            if (orphaned > 0)
                return CatalogueWriteResult.Orphans(
                    $"The slug cannot change: {orphaned} lesson{(orphaned == 1 ? "" : "s")} still refer to \"{existing.Slug}\".");
        }

        // $set of the named fields only, so anything else on the document is preserved.
        var update = Builders<CatalogueDocument>.Update
            .Set(x => x.Slug, slug)
            .Set(x => x.Name, input.Name.Trim())
            .Set(x => x.SortOrder, input.SortOrder)
            .Set(x => x.Active, input.Active)
            .Set(x => x.Description, Trimmed(input.Description))
            .Set(x => x.UpdatedAt, DateTime.UtcNow);

        try
        {
            var saved = await Items.FindOneAndUpdateAsync(
                F.Eq(x => x.Id, oid), update,
                new FindOneAndUpdateOptions<CatalogueDocument> { ReturnDocument = ReturnDocument.After },
                ct);

            return saved is null
                ? CatalogueWriteResult.Missing(Noun)
                : CatalogueWriteResult.Done(await MapAsync(saved, ct));
        }
        catch (MongoCommandException e) when (e.Code == 11000)
        {
            return CatalogueWriteResult.Taken(Noun, slug);
        }
    }

    public async Task<CatalogueWriteResult> DeleteAsync(string id, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return CatalogueWriteResult.Missing(Noun);

        var existing = await Items.Find(F.Eq(x => x.Id, oid)).FirstOrDefaultAsync(ct);
        if (existing is null) return CatalogueWriteResult.Missing(Noun);

        var attached = await CountLessonsAsync(existing.Slug, ct);
        if (attached > 0)
            return CatalogueWriteResult.Orphans(
                $"\"{existing.Name}\" cannot be deleted: {attached} lesson{(attached == 1 ? "" : "s")} still carry it. " +
                $"Make the {Noun} inactive instead, or retag those lessons first.");

        await Items.DeleteOneAsync(F.Eq(x => x.Id, oid), ct);
        return CatalogueWriteResult.Done(await MapAsync(existing, ct));
    }

    /// <summary>
    /// How many lessons name this slug in their products or roles array. Mongo matches an array
    /// field against a scalar element-wise, so this is the same expression whether the lesson's
    /// field holds one entry or several - and it counts nothing at all while no lesson has the
    /// field, which is every lesson today.
    /// </summary>
    private Task<long> CountLessonsAsync(string slug, CancellationToken ct) =>
        Insights.CountDocumentsAsync(
            Builders<BsonDocument>.Filter.Eq(_lessonField, slug), cancellationToken: ct);

    private async Task<CatalogueResponse> MapAsync(CatalogueDocument d, CancellationToken ct) => new()
    {
        Id = d.Id.ToString(),
        Slug = d.Slug,
        Name = d.Name,
        SortOrder = d.SortOrder,
        Active = d.Active,
        Description = d.Description,
        UpdatedAt = d.UpdatedAt,
        LessonCount = await CountLessonsAsync(d.Slug, ct)
    };

    /// <summary>
    /// Null for a blank box rather than "". With [BsonIgnoreIfNull] the field is then absent on
    /// the document instead of present and empty.
    /// </summary>
    private static string? Trimmed(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>rr_products. One line, so the store itself need not know which catalogue it is.</summary>
public sealed class MongoProductCatalogueStore(MongoConnection mongo, ILogger<MongoProductCatalogueStore> log)
    : MongoCatalogueStoreAdapter(new MongoCatalogueStore(mongo, log, "products", "products", "product")),
      IProductCatalogueStore;

/// <summary>rr_roles.</summary>
public sealed class MongoRoleCatalogueStore(MongoConnection mongo, ILogger<MongoRoleCatalogueStore> log)
    : MongoCatalogueStoreAdapter(new MongoCatalogueStore(mongo, log, "roles", "roles", "role")),
      IRoleCatalogueStore;

/// <summary>
/// Forwards to the one implementation. It exists only so the two catalogues can be separate types
/// for dependency injection without the store being written twice.
/// </summary>
public abstract class MongoCatalogueStoreAdapter(ICatalogueStore inner) : ICatalogueStore
{
    public string Noun => inner.Noun;
    public Task<List<CatalogueResponse>> ListAsync(CancellationToken ct) => inner.ListAsync(ct);
    public Task<CatalogueResponse?> GetAsync(string id, CancellationToken ct) => inner.GetAsync(id, ct);
    public Task<CatalogueWriteResult> CreateAsync(CatalogueRequest i, CancellationToken ct) => inner.CreateAsync(i, ct);
    public Task<CatalogueWriteResult> UpdateAsync(string id, CatalogueRequest i, CancellationToken ct) => inner.UpdateAsync(id, i, ct);
    public Task<CatalogueWriteResult> DeleteAsync(string id, CancellationToken ct) => inner.DeleteAsync(id, ct);
    public Task EnsureIndexesAsync(CancellationToken ct) => inner.EnsureIndexesAsync(ct);
}
