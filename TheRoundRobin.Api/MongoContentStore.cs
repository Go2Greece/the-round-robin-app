using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace TheRoundRobin.Api;

/// <summary>Reads the rr_ collections in MongoDB Atlas. This is the only file that talks to the database.</summary>
public sealed class MongoContentStore : IContentStore
{
    private readonly IMongoDatabase _db;
    private readonly string _prefix;

    public MongoContentStore(MongoConnection mongo)
    {
        _db = mongo.Database;
        _prefix = mongo.Prefix;
    }

    private IMongoCollection<BsonDocument> Coll(string name) => _db.GetCollection<BsonDocument>(_prefix + name);

    private static readonly FilterDefinitionBuilder<BsonDocument> F = Builders<BsonDocument>.Filter;
    private static readonly FilterDefinition<BsonDocument> Published = F.Eq("status", "published");

    /// <summary>
    /// A live alert: published, its publication time reached, and not past any expiry. Documents
    /// written before expiry existed simply have no expiresAt, so they stay live.
    /// </summary>
    private static FilterDefinition<BsonDocument> LiveAlert(DateTime nowUtc) =>
        Published
        & F.Lte("publishedAt", nowUtc)
        & F.Or(F.Exists("expiresAt", false), F.Eq("expiresAt", BsonNull.Value), F.Gt("expiresAt", nowUtc));

    public async Task<bool> PingAsync(CancellationToken ct)
    {
        await _db.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: ct);
        return true;
    }

    // -----------------------------------------------------------------------------------
    //  What a subscriber is allowed to see of a vendor.
    //
    //  An allow-list, for the same reason the insight ones are. This method used to hand the
    //  whole document to Plain(), so privateDescription would have gone straight to the app the
    //  day it was added. Anything new on rr_vendors is private until it is named here.
    // -----------------------------------------------------------------------------------
    private static readonly string[] PublicVendorFields =
    [
        "slug", "name", "label", "sortOrder", "active", "publicDescription"
    ];

    private static ProjectionDefinition<BsonDocument> VendorPublic =>
        Builders<BsonDocument>.Projection.Combine(
            PublicVendorFields.Select(f => Builders<BsonDocument>.Projection.Include(f)));

    public async Task<List<Dictionary<string, object?>>> GetVendorsAsync(CancellationToken ct)
    {
        var docs = await Coll("vendors").Find(F.Eq("active", true))
            .Project<BsonDocument>(VendorPublic)
            .Sort(Builders<BsonDocument>.Sort.Ascending("sortOrder")).ToListAsync(ct);
        return docs.Select(Plain).ToList();
    }

    // -----------------------------------------------------------------------------------
    //  What a subscriber is allowed to see of a lesson.
    //
    //  These are allow-lists, naming every field that goes out, and that is the whole point.
    //  An exclude-list would be a deny-list: every field added to rr_insights later would be
    //  public by default and would have to be remembered and excluded by hand. The editorial
    //  workflow added privateInstructions, revisionInstructions and generationError, which are
    //  internal, so the default has to be "not sent" rather than "sent unless someone noticed".
    //
    //  A new field reaches the app only by being added here, deliberately.
    // -----------------------------------------------------------------------------------

    private static readonly string[] PublicInsightFields =
    [
        "_id", "slug", "vendor", "vendorLabel", "product", "title",
        "publishDate", "durationSeconds", "durationLabel", "template", "minAppVersion",

        // Added on purpose: the app needs it to decide whether to show the website link.
        // Everything in this list is a deliberate decision to make a field public.
        "publishToWeb",

        // The app needs the recording and its anchors to play a lesson narrated. Added on
        // purpose, like every other entry here.
        "narration"
    ];

    /// <summary>A lesson in a list: no animation and no teaching text, so the list stays small.</summary>
    private static ProjectionDefinition<BsonDocument> InsightHeading =>
        Builders<BsonDocument>.Projection.Combine(
            PublicInsightFields.Select(f => Builders<BsonDocument>.Projection.Include(f)));

    /// <summary>A whole lesson: the public heading fields plus what is needed to play it.</summary>
    private static ProjectionDefinition<BsonDocument> InsightFull =>
        Builders<BsonDocument>.Projection.Combine(
            PublicInsightFields.Concat(["content", "body", "further"])
                .Select(f => Builders<BsonDocument>.Projection.Include(f)));

    public async Task<List<Dictionary<string, object?>>> GetInsightListAsync(string? vendor, int limit, CancellationToken ct)
    {
        var filter = Published;
        if (!string.IsNullOrEmpty(vendor)) filter &= F.Eq("vendor", vendor);
        var docs = await Coll("insights").Find(filter)
            .Project(InsightHeading)
            .Sort(Builders<BsonDocument>.Sort.Descending("publishDate"))
            .Limit(limit).ToListAsync(ct);
        return docs.Select(Plain).ToList();
    }

    // -----------------------------------------------------------------------------------
    //  A lesson arrives with the template that draws it.
    //
    //  Graham's call, 27 December 2026, and it replaced a worse idea. The first attempt had the
    //  app download every template and cache them all, which is what you do for a handful of
    //  assets and is wrong for fifty: 523 KB and fifty requests on a cold start, for a reader who
    //  opens one lesson a day and needs exactly one template to draw it.
    //
    //  So the join happens here instead. A lesson names its template, $lookup fetches that one
    //  document, and both come back in a single round trip. The phone stores no catalogue, there
    //  is nothing to keep in step, and a template can never be missing for a lesson that needs it
    //  because they travel together.
    //
    //  Only what draws it is taken: name, renderer and css. The schema and rules stay out, since
    //  those are for authoring and the app validates nothing. So does the template's version: the
    //  app keeps no template between lessons, so it has nothing to compare a version against, and
    //  sending one would also trip the privacy guard, which searches the response text for the
    //  lesson's own "version" field.
    // -----------------------------------------------------------------------------------
    private static readonly string[] TemplateFieldsForTheApp = ["name", "renderer", "css"];

    private BsonDocument[] WithTemplate(FilterDefinition<BsonDocument> filter, BsonDocument? sort, int limit)
    {
        var project = new BsonDocument();
        foreach (var f in PublicInsightFields.Concat(["content", "body", "further"])) project[f] = 1;
        // The joined template, reduced to what draws it. $lookup yields an array; the lesson names
        // one template, so the first element is it, and a lesson whose template is missing from
        // rr_templates gets null rather than an empty array to pick apart in the app.
        project["templateDoc"] = new BsonDocument("$let", new BsonDocument
        {
            ["vars"] = new BsonDocument("t", new BsonDocument("$arrayElemAt", new BsonArray { "$_tpl", 0 })),
            ["in"] = new BsonDocument("$cond", new BsonArray
            {
                new BsonDocument("$ifNull", new BsonArray { "$$t", false }),
                new BsonDocument(TemplateFieldsForTheApp.ToDictionary(f => f, f => (BsonValue)$"$$t.{f}")),
                BsonNull.Value
            })
        });

        var stages = new List<BsonDocument> { new("$match", filter.Render(new RenderArgs<BsonDocument>(
            BsonSerializer.SerializerRegistry.GetSerializer<BsonDocument>(), BsonSerializer.SerializerRegistry))) };
        if (sort is not null) stages.Add(new BsonDocument("$sort", sort));
        stages.Add(new BsonDocument("$limit", limit));
        stages.Add(new BsonDocument("$lookup", new BsonDocument
        {
            ["from"] = _prefix + "templates",
            // Matched on the name AND on being published. A draft template is code nobody has
            // reviewed, and the app runs what it is sent, so it must not be reachable even by a
            // lesson that names it. MongoTemplateSource already refuses to validate against a
            // draft; this closes the other door.
            ["let"] = new BsonDocument("n", "$template"),
            ["pipeline"] = new BsonArray
            {
                new BsonDocument("$match", new BsonDocument("$expr", new BsonDocument("$and", new BsonArray
                {
                    new BsonDocument("$eq", new BsonArray { "$name", "$$n" }),
                    // A document with no status predates the field and is read as published,
                    // which is how every other absent field in this database is treated. Only a
                    // template explicitly marked otherwise is withheld.
                    new BsonDocument("$ne", new BsonArray
                    {
                        new BsonDocument("$ifNull", new BsonArray { "$status", "published" }),
                        "draft"
                    })
                }))),
                new BsonDocument("$limit", 1)
            },
            ["as"] = "_tpl"
        }));
        stages.Add(new BsonDocument("$project", project));
        return [.. stages];
    }

    private async Task<Dictionary<string, object?>?> OneWithTemplateAsync(
        FilterDefinition<BsonDocument> filter, BsonDocument? sort, CancellationToken ct)
    {
        var pipeline = PipelineDefinition<BsonDocument, BsonDocument>.Create(WithTemplate(filter, sort, 1));
        var doc = await (await Coll("insights").AggregateAsync(pipeline, cancellationToken: ct))
            .FirstOrDefaultAsync(ct);
        return doc is null ? null : Plain(doc);
    }

    public Task<Dictionary<string, object?>?> GetTodayInsightAsync(string vendor, DateTime nowUtc, CancellationToken ct) =>
        OneWithTemplateAsync(
            Published & F.Eq("vendor", vendor) & F.Lte("publishDate", nowUtc),
            new BsonDocument("publishDate", -1), ct);

    public Task<Dictionary<string, object?>?> GetInsightAsync(string slug, CancellationToken ct) =>
        OneWithTemplateAsync(Published & F.Eq("slug", slug), null, ct);

    /// <summary>
    /// The fields an alert shows the app, named rather than excluded, for the same reason the
    /// insight projection is an allow-list: a field added to rr_alerts is private until someone
    /// puts it here on purpose. status, sendPush, allVendors and vendors are administration's
    /// business and stay out. detail is included so the list can report whether there is any, and
    /// is stripped from each row before it leaves.
    /// </summary>
    private static readonly string[] PublicAlertFields =
    [
        "slug", "type", "severity", "organisation", "title", "summary",
        "publishedAt", "expiresAt", "detail"
    ];

    private static ProjectionDefinition<BsonDocument> AlertPublic =>
        Builders<BsonDocument>.Projection.Combine(
            PublicAlertFields.Select(f => Builders<BsonDocument>.Projection.Include(f)));

    /// <summary>
    /// Who an alert is for. An alert for all vendors reaches everybody; one naming vendors reaches
    /// only subscribers who follow at least one of them. An alert with no allVendors field at all
    /// predates vendor targeting and was global, which is how every alert behaved before, so it is
    /// read that way rather than as reaching nobody.
    /// </summary>
    private static FilterDefinition<BsonDocument> EligibleFor(IReadOnlyList<string>? followed)
    {
        if (followed is null || followed.Count == 0) return F.Empty;
        return F.Or(
            F.Eq("allVendors", true),
            F.Exists("allVendors", false),
            F.In("vendors", followed));
    }

    public async Task<List<Dictionary<string, object?>>> GetAlertListAsync(
        string? type, IReadOnlyList<string>? followed, int limit, CancellationToken ct)
    {
        var filter = LiveAlert(DateTime.UtcNow) & EligibleFor(followed);
        if (!string.IsNullOrEmpty(type)) filter &= F.Eq("type", type);
        var docs = await Coll("alerts").Find(filter)
            .Project<BsonDocument>(AlertPublic)
            .Sort(Builders<BsonDocument>.Sort.Descending("publishedAt"))
            .Limit(limit).ToListAsync(ct);
        return docs.Select(d =>
        {
            var hasDetail = d.Contains("detail") && !d["detail"].IsBsonNull;
            d.Remove("detail");
            var plain = Plain(d);
            plain["hasDetail"] = hasDetail;
            return plain;
        }).ToList();
    }

    public async Task<Dictionary<string, object?>?> GetAlertAsync(string slug, CancellationToken ct)
    {
        var doc = await Coll("alerts").Find(LiveAlert(DateTime.UtcNow) & F.Eq("slug", slug))
            .Project<BsonDocument>(AlertPublic).FirstOrDefaultAsync(ct);
        return doc is null ? null : Plain(doc);
    }

    /// <summary>Turns a stored document into plain JSON-ready values, dropping the database's own id.</summary>
    private static Dictionary<string, object?> Plain(BsonDocument doc)
    {
        doc.Remove("_id");
        return (Dictionary<string, object?>)ToPlain(doc)!;
    }

    private static object? ToPlain(BsonValue value) => value.BsonType switch
    {
        BsonType.Document => value.AsBsonDocument.ToDictionary(e => e.Name, e => ToPlain(e.Value)),
        BsonType.Array => value.AsBsonArray.Select(ToPlain).ToList(),
        BsonType.String => value.AsString,
        BsonType.Boolean => value.AsBoolean,
        BsonType.Int32 => value.AsInt32,
        BsonType.Int64 => value.AsInt64,
        BsonType.Double => value.AsDouble,
        BsonType.Decimal128 => (double)value.AsDecimal,
        BsonType.DateTime => value.ToUniversalTime(),
        BsonType.ObjectId => value.AsObjectId.ToString(),
        BsonType.Null or BsonType.Undefined => null,
        _ => value.ToString()
    };
}
