using MongoDB.Bson;
using MongoDB.Driver;

namespace TheRoundRobin.Api.Admin;

/// <summary>Reads and updates rr_legal_documents. It never inserts and never deletes.</summary>
public sealed class MongoLegalDocumentStore(MongoConnection mongo) : ILegalDocumentStore
{
    private IMongoCollection<LegalDocument> Docs => mongo.Collection<LegalDocument>("legal_documents");
    private static readonly FilterDefinitionBuilder<LegalDocument> F = Builders<LegalDocument>.Filter;

    public async Task<List<LegalDocumentResponse>> ListAsync(CancellationToken ct)
    {
        var docs = await Docs.Find(FilterDefinition<LegalDocument>.Empty)
            .Sort(Builders<LegalDocument>.Sort.Ascending(d => d.Title))
            .ToListAsync(ct);

        return docs.Select(Map).ToList();
    }

    public async Task<LegalDocumentResponse?> GetAsync(string id, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return null;
        var doc = await Docs.Find(F.Eq(d => d.Id, oid)).FirstOrDefaultAsync(ct);
        return doc is null ? null : Map(doc);
    }

    public async Task<LegalDocumentResponse?> UpdateAsync(string id, LegalDocumentRequest input, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return null;

        // $set of the editable fields only. The slug and the id are not touched, and any other
        // field on the document is left as it was. IsUpsert stays false: a missing document is a 404.
        var update = Builders<LegalDocument>.Update
            .Set(d => d.Title, input.Title.Trim())
            .Set(d => d.ContentRaw, (BsonValue)input.Content.Replace("\r\n", "\n").Trim())
            .Set(d => d.Version, input.Version.Trim())
            .Set(d => d.EffectiveDate, input.EffectiveDate?.ToUniversalTime())
            .Set(d => d.UpdatedAt, DateTime.UtcNow);

        var saved = await Docs.FindOneAndUpdateAsync(
            F.Eq(d => d.Id, oid), update,
            new FindOneAndUpdateOptions<LegalDocument> { ReturnDocument = ReturnDocument.After, IsUpsert = false },
            ct);

        return saved is null ? null : Map(saved);
    }

    private static LegalDocumentResponse Map(LegalDocument d) => new()
    {
        Id = d.Id.ToString(),
        Slug = d.Slug,
        Title = d.Title,
        Content = d.Content,
        Version = d.Version,
        EffectiveDate = d.EffectiveDate,
        UpdatedAt = d.UpdatedAt
    };
}
