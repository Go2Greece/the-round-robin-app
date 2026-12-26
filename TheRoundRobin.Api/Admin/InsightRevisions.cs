using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// One earlier version of a lesson's generated work, in rr_insight_revisions.
/// <para>
/// Written just before a new submission overwrites what was there, so a regeneration can never
/// silently destroy the previous attempt. Read-only afterwards: nothing updates or deletes these.
/// </para>
/// </summary>
[BsonIgnoreExtraElements]
public sealed class InsightRevisionDocument
{
    [BsonId, BsonIgnoreIfDefault] public ObjectId Id { get; set; }

    /// <summary>The lesson this is a revision of.</summary>
    [BsonElement("insightId")] public ObjectId InsightId { get; set; }

    /// <summary>Carried along so a revision is still readable if the lesson is renamed.</summary>
    [BsonElement("slug"), BsonIgnoreIfNull] public string? Slug { get; set; }
    [BsonElement("title"), BsonIgnoreIfNull] public string? Title { get; set; }

    /// <summary>1 for the first superseded version, counting up.</summary>
    [BsonElement("revision")] public int Revision { get; set; }

    [BsonElement("template"), BsonIgnoreIfNull] public string? Template { get; set; }

    /// <summary>The animation JSON as it was.</summary>
    [BsonElement("content"), BsonIgnoreIfNull] public BsonDocument? Content { get; set; }

    /// <summary>The teaching paragraphs as they were.</summary>
    [BsonElement("body"), BsonIgnoreIfNull] public List<string>? Body { get; set; }

    [BsonElement("further"), BsonIgnoreIfNull] public FurtherReading? Further { get; set; }

    /// <summary>What the reviewer had asked for, which is why this version was replaced.</summary>
    [BsonElement("revisionInstructions"), BsonIgnoreIfNull] public string? RevisionInstructions { get; set; }

    /// <summary>The lesson's status at the moment it was superseded.</summary>
    [BsonElement("status"), BsonIgnoreIfNull] public string? Status { get; set; }

    [BsonElement("createdAt")] public DateTime CreatedAt { get; set; }
}

/// <summary>A revision as the administration site reads it.</summary>
public sealed class InsightRevision
{
    public string Id { get; set; } = "";
    public string InsightId { get; set; } = "";
    public int Revision { get; set; }
    public string Template { get; set; } = "";
    public JsonNode? Content { get; set; }
    public List<string> Body { get; set; } = [];
    public FurtherReadingDto? Further { get; set; }
    public string RevisionInstructions { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public interface IInsightRevisionStore
{
    Task EnsureIndexesAsync(CancellationToken ct);

    /// <summary>
    /// Keeps the lesson's current generated work as a revision. Does nothing when there is nothing
    /// worth keeping, so a first generation does not create an empty revision.
    /// </summary>
    Task RecordAsync(InsightDocument current, CancellationToken ct);

    Task<List<InsightRevision>> ListAsync(string insightId, CancellationToken ct);
    Task<InsightRevision?> GetAsync(string revisionId, CancellationToken ct);
}

public sealed class MongoInsightRevisionStore(MongoConnection mongo, ILogger<MongoInsightRevisionStore> log)
    : IInsightRevisionStore
{
    private static readonly FilterDefinitionBuilder<InsightRevisionDocument> F =
        Builders<InsightRevisionDocument>.Filter;

    private IMongoCollection<InsightRevisionDocument> Revisions =>
        mongo.Collection<InsightRevisionDocument>("insight_revisions");

    public async Task EnsureIndexesAsync(CancellationToken ct)
    {
        var k = Builders<InsightRevisionDocument>.IndexKeys;
        try
        {
            await Revisions.Indexes.CreateManyAsync(
            [
                // Newest first for one lesson, and the pair is unique so a revision number cannot repeat.
                new CreateIndexModel<InsightRevisionDocument>(
                    k.Ascending(x => x.InsightId).Descending(x => x.Revision),
                    new CreateIndexOptions { Name = "rr_insight_revisions_insight_revision", Unique = true })
            ], ct);
        }
        catch (MongoCommandException e)
        {
            log.LogWarning(e, "Could not create the rr_insight_revisions indexes.");
        }
    }

    public async Task RecordAsync(InsightDocument current, CancellationToken ct)
    {
        // Nothing generated yet means nothing to lose.
        if (current.Content is null && (current.Body is null || current.Body.Count == 0)) return;

        var previous = await Revisions
            .Find(F.Eq(x => x.InsightId, current.Id))
            .SortByDescending(x => x.Revision)
            .Limit(1)
            .FirstOrDefaultAsync(ct);

        var revision = new InsightRevisionDocument
        {
            InsightId = current.Id,
            Slug = current.Slug,
            Title = current.Title,
            Revision = (previous?.Revision ?? 0) + 1,
            Template = current.Template,
            Content = current.Content?.DeepClone().AsBsonDocument,
            Body = current.Body is null ? null : [.. current.Body],
            Further = current.Further is null ? null
                : new FurtherReading { Label = current.Further.Label, Url = current.Further.Url },
            RevisionInstructions = current.RevisionInstructions,
            Status = current.Status,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            await Revisions.InsertOneAsync(revision, cancellationToken: ct);
        }
        catch (MongoWriteException e) when (e.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            // Two submissions at once both picked the same number. Retry once with the next one.
            revision.Revision++;
            await Revisions.InsertOneAsync(revision, cancellationToken: ct);
        }
    }

    public async Task<List<InsightRevision>> ListAsync(string insightId, CancellationToken ct)
    {
        if (!ObjectId.TryParse(insightId, out var oid)) return [];

        var docs = await Revisions
            .Find(F.Eq(x => x.InsightId, oid))
            .SortByDescending(x => x.Revision)
            .ToListAsync(ct);

        return [.. docs.Select(Map)];
    }

    public async Task<InsightRevision?> GetAsync(string revisionId, CancellationToken ct)
    {
        if (!ObjectId.TryParse(revisionId, out var oid)) return null;
        var doc = await Revisions.Find(F.Eq(x => x.Id, oid)).FirstOrDefaultAsync(ct);
        return doc is null ? null : Map(doc);
    }

    private static InsightRevision Map(InsightRevisionDocument d) => new()
    {
        Id = d.Id.ToString(),
        InsightId = d.InsightId.ToString(),
        Revision = d.Revision,
        Template = d.Template ?? "",
        Content = MongoInsightAdminStore.ToJson(d.Content),
        Body = d.Body ?? [],
        Further = d.Further is null ? null
            : new FurtherReadingDto { Label = d.Further.Label, Url = d.Further.Url },
        RevisionInstructions = d.RevisionInstructions ?? "",
        Status = d.Status ?? "",
        CreatedAt = d.CreatedAt
    };
}
