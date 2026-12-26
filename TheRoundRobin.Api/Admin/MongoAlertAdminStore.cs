using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Driver;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// rr_alerts for the administration panel. Writes are a $set of the named fields only, so anything
/// else already on a document survives.
/// </summary>
public sealed partial class MongoAlertAdminStore(MongoConnection mongo, ILogger<MongoAlertAdminStore> log)
    : IAlertAdminStore
{
    private IMongoCollection<AlertDocument> Alerts => mongo.Collection<AlertDocument>("alerts");
    private IMongoCollection<VendorDocument> Vendors => mongo.Collection<VendorDocument>("vendors");
    private static readonly FilterDefinitionBuilder<AlertDocument> F = Builders<AlertDocument>.Filter;

    [GeneratedRegex("[^a-z0-9]+")] private static partial Regex NotSlug();

    public async Task EnsureIndexesAsync(CancellationToken ct)
    {
        try
        {
            await Alerts.Indexes.CreateManyAsync(
            [
                // The app fetches an alert by slug, so it has to be unique and quick.
                new CreateIndexModel<AlertDocument>(
                    Builders<AlertDocument>.IndexKeys.Ascending(a => a.Slug),
                    new CreateIndexOptions { Unique = true, Name = "rr_alerts_slug_unique" }),

                // The feed and the admin list both read newest first within a status.
                new CreateIndexModel<AlertDocument>(
                    Builders<AlertDocument>.IndexKeys.Ascending(a => a.Status).Descending(a => a.PublishedAt),
                    new CreateIndexOptions { Name = "rr_alerts_status_published" }),

                // Eligibility looks alerts up by the vendors they target.
                new CreateIndexModel<AlertDocument>(
                    Builders<AlertDocument>.IndexKeys.Ascending(a => a.Vendors),
                    new CreateIndexOptions { Name = "rr_alerts_vendors" })
            ], ct);
        }
        catch (MongoCommandException e)
        {
            // An index that already exists with different options should not stop the API starting.
            log.LogWarning("rr_alerts indexes were not created: {Reason}", e.Message);
        }
    }

    public async Task<AlertPage> ListAsync(AlertQuery query, CancellationToken ct)
    {
        var filter = F.Empty;

        if (query.Type is { } type) filter &= F.Eq(a => a.Type, AlertValues.Store(type));
        if (query.Severity is { } sev) filter &= F.Eq(a => a.Severity, AlertValues.Store(sev));

        if (query.Status is { } status)
            filter &= status == AlertStatus.Published
                // A legacy document has no status field but has always been served as published.
                ? F.Or(F.Eq(a => a.Status, "published"), F.Exists(a => a.Status, false))
                : F.Eq(a => a.Status, AlertValues.Store(status));

        if (!string.IsNullOrWhiteSpace(query.Vendor))
        {
            var vendor = query.Vendor.Trim().ToLowerInvariant();
            // "All vendors" covers every vendor, and so does a legacy document with no targeting.
            filter &= F.Or(
                F.AnyEq(a => a.Vendors, vendor),
                F.Eq(a => a.AllVendors, true),
                F.Exists(a => a.AllVendors, false));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var safe = Regex.Escape(query.Search.Trim());
            var like = new BsonRegularExpression(safe, "i");
            filter &= F.Or(F.Regex(a => a.Title, like), F.Regex(a => a.Organisation, like));
        }

        var page = Math.Max(query.Page, 1);
        var size = Math.Clamp(query.PageSize, 1, 200);

        var total = await Alerts.CountDocumentsAsync(filter, cancellationToken: ct);
        var docs = await Alerts.Find(filter)
            .Sort(Builders<AlertDocument>.Sort.Descending(a => a.PublishedAt).Descending(a => a.Id))
            .Skip((page - 1) * size)
            .Limit(size)
            .ToListAsync(ct);

        return new AlertPage { Items = docs.Select(Map).ToList(), Total = total, Page = page, PageSize = size };
    }

    public async Task<AlertResponse?> GetAsync(string id, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return null;
        var doc = await Alerts.Find(F.Eq(a => a.Id, oid)).FirstOrDefaultAsync(ct);
        return doc is null ? null : Map(doc);
    }

    public async Task<AlertWriteResult> CreateAsync(AlertRequest input, CancellationToken ct)
    {
        if (await UnknownVendorAsync(input, ct) is { } bad) return bad;

        var now = DateTime.UtcNow;
        var doc = new AlertDocument
        {
            Id = ObjectId.GenerateNewId(),
            Slug = await FreeSlugAsync(input.Title, ct),
            CreatedAt = now,
            UpdatedAt = now
        };
        ApplyTo(doc, input);

        await Alerts.InsertOneAsync(doc, cancellationToken: ct);
        return AlertWriteResult.Ok(Map(doc));
    }

    public async Task<AlertWriteResult> UpdateAsync(string id, AlertRequest input, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return AlertWriteResult.NotFound();
        if (await UnknownVendorAsync(input, ct) is { } bad) return bad;

        var current = await Alerts.Find(F.Eq(a => a.Id, oid)).FirstOrDefaultAsync(ct);
        if (current is null) return AlertWriteResult.NotFound();

        // Start from the stored document so the slug, createdAt and any field outside the DTO stay.
        ApplyTo(current, input);
        current.UpdatedAt = DateTime.UtcNow;

        // A $set of named fields only: nothing on the document is dropped by this write.
        var update = Builders<AlertDocument>.Update
            .Set(a => a.Type, current.Type)
            .Set(a => a.Severity, current.Severity)
            .Set(a => a.Organisation, current.Organisation)
            .Set(a => a.Title, current.Title)
            .Set(a => a.Summary, current.Summary)
            .Set(a => a.AllVendors, current.AllVendors)
            .Set(a => a.Vendors, current.Vendors)
            .Set(a => a.Status, current.Status)
            .Set(a => a.SendPush, current.SendPush)
            .Set(a => a.PublishedAt, current.PublishedAt)
            .Set(a => a.ExpiresAt, current.ExpiresAt)
            .Set(a => a.Detail, current.Detail)
            .Set(a => a.UpdatedAt, current.UpdatedAt);

        var saved = await Alerts.FindOneAndUpdateAsync(
            F.Eq(a => a.Id, oid), update,
            new FindOneAndUpdateOptions<AlertDocument> { ReturnDocument = ReturnDocument.After, IsUpsert = false },
            ct);

        return saved is null ? AlertWriteResult.NotFound() : AlertWriteResult.Ok(Map(saved));
    }

    public async Task<AlertWriteResult> DeleteAsync(string id, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return AlertWriteResult.NotFound();

        var doc = await Alerts.Find(F.Eq(a => a.Id, oid)).FirstOrDefaultAsync(ct);
        if (doc is null) return AlertWriteResult.NotFound();

        var status = AlertValues.ReadStatus(doc.Status);
        if (status != AlertStatus.Draft)
            return AlertWriteResult.DeleteNeedsDraft(
                $"\"{doc.Title}\" is {status.ToString().ToLowerInvariant()}, so it cannot be deleted. " +
                "Withdraw it instead: subscribers may already have seen it.");

        await Alerts.DeleteOneAsync(F.Eq(a => a.Id, oid), ct);
        return AlertWriteResult.Ok(Map(doc));
    }

    /// <summary>Checks every named vendor slug against rr_vendors.</summary>
    private async Task<AlertWriteResult?> UnknownVendorAsync(AlertRequest input, CancellationToken ct)
    {
        if (input.AllVendors || input.Vendors.Count == 0) return null;

        var wanted = input.Vendors.Select(v => v.Trim().ToLowerInvariant()).Distinct().ToList();
        var known = await Vendors.Find(Builders<VendorDocument>.Filter.In(v => v.Slug, wanted))
            .Project(v => v.Slug).ToListAsync(ct);

        var missing = wanted.Except(known, StringComparer.OrdinalIgnoreCase).ToList();
        return missing.Count == 0
            ? null
            : AlertWriteResult.UnknownVendor(
                missing.Count == 1
                    ? $"\"{missing[0]}\" is not a vendor."
                    : $"These are not vendors: {string.Join(", ", missing)}.");
    }

    /// <summary>A readable slug from the title, with a counter if that one is taken.</summary>
    private async Task<string> FreeSlugAsync(string title, CancellationToken ct)
    {
        var root = NotSlug().Replace(title.ToLowerInvariant(), "-").Trim('-');
        if (root.Length == 0) root = "alert";
        if (root.Length > 70) root = root[..70].Trim('-');

        var slug = root;
        for (var n = 2; await Alerts.Find(F.Eq(a => a.Slug, slug)).AnyAsync(ct); n++)
            slug = $"{root}-{n}";

        return slug;
    }

    /// <summary>Copies the editable fields onto a document, in the casing the app expects.</summary>
    private static void ApplyTo(AlertDocument doc, AlertRequest input)
    {
        doc.Type = AlertValues.Store(input.Type);
        doc.Severity = input.Severity is { } s ? AlertValues.Store(s) : null;
        doc.Organisation = input.Organisation.Trim();
        doc.Title = input.Title.Trim();
        doc.Summary = input.Summary.Trim();
        doc.AllVendors = input.AllVendors;
        doc.Vendors = input.AllVendors
            ? []
            : input.Vendors.Select(v => v.Trim().ToLowerInvariant())
                   .Where(v => v.Length > 0).Distinct().ToList();
        doc.Status = AlertValues.Store(input.Status);
        doc.SendPush = input.SendPush;
        doc.PublishedAt = input.PublishedAt?.ToUniversalTime();
        doc.ExpiresAt = input.ExpiresAt?.ToUniversalTime();
        doc.Detail = ToDetail(input.Detail);
    }

    private static AlertDetail? ToDetail(AlertDetailDto? dto)
    {
        if (dto is null) return null;

        var facts = (dto.Facts ?? [])
            .Where(f => !string.IsNullOrWhiteSpace(f.Label) || !string.IsNullOrWhiteSpace(f.Value))
            .Select(f => new AlertFact
            {
                Label = f.Label.Trim(),
                Value = f.Value.Trim(),
                // Written only when true, matching the documents already stored.
                Mono = f.Mono ? true : null
            }).ToList();

        var sections = (dto.Sections ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s.Title))
            .Select(s =>
            {
                var steps = (s.Steps ?? []).Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
                return new AlertSection
                {
                    Title = s.Title.Trim(),
                    // Exactly one of the two is set. steps must be absent rather than empty: the app
                    // branches on its truthiness, and in JavaScript [] is truthy.
                    Text = steps.Count > 0 ? null : s.Text?.Trim(),
                    Steps = steps.Count > 0 ? steps : null
                };
            }).ToList();

        var sources = (dto.Sources ?? []).Select(x => x.Trim()).Where(x => x.Length > 0).ToList();

        var empty = string.IsNullOrWhiteSpace(dto.Published)
                    && facts.Count == 0 && sections.Count == 0 && sources.Count == 0;

        return empty ? null : new AlertDetail
        {
            Published = string.IsNullOrWhiteSpace(dto.Published) ? null : dto.Published.Trim(),
            Facts = facts.Count > 0 ? facts : null,
            Sections = sections.Count > 0 ? sections : null,
            Sources = sources.Count > 0 ? sources : null
        };
    }

    private static AlertResponse Map(AlertDocument d) => new()
    {
        Id = d.Id.ToString(),
        Slug = d.Slug,
        Type = AlertValues.ReadType(d.Type) ?? AlertType.News,
        Severity = AlertValues.ReadSeverity(d.Severity),
        Organisation = d.Organisation,
        Title = d.Title,
        Summary = d.Summary,
        // No targeting at all means the document predates this module, when every published alert
        // went to everyone. Reading it as global keeps that behaviour exactly.
        AllVendors = d.AllVendors ?? true,
        Vendors = d.Vendors ?? [],
        Status = AlertValues.ReadStatus(d.Status),
        SendPush = d.SendPush ?? false,
        PublishedAt = d.PublishedAt,
        ExpiresAt = d.ExpiresAt,
        CreatedAt = d.CreatedAt,
        UpdatedAt = d.UpdatedAt,
        LegacyTargeting = d.AllVendors is null,
        Detail = d.Detail is null ? null : new AlertDetailDto
        {
            Published = d.Detail.Published,
            Facts = (d.Detail.Facts ?? []).Select(f => new AlertFactDto
            { Label = f.Label, Value = f.Value, Mono = f.Mono ?? false }).ToList(),
            Sections = (d.Detail.Sections ?? []).Select(s => new AlertSectionDto
            { Title = s.Title, Text = s.Text, Steps = s.Steps ?? [] }).ToList(),
            Sources = d.Detail.Sources ?? []
        }
    };
}
