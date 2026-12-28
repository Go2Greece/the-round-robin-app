using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;
using TheRoundRobin.Api.Templates;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// rr_insights for the administration site and the content-generation surface.
///
/// <para>
/// Every write is a $set of named fields, never a whole-document replacement, so a field nobody
/// here has modelled survives untouched. Nothing migrates existing documents: they gain the
/// editorial fields the first time they are saved.
/// </para>
/// </summary>
public sealed class MongoInsightAdminStore(
    MongoConnection mongo,
    IVendorAdminStore vendors,
    TemplateRegistry templates,
    IInsightRevisionStore revisions,
    ILogger<MongoInsightAdminStore> log) : IInsightAdminStore
{
    private static readonly FilterDefinitionBuilder<InsightDocument> F = Builders<InsightDocument>.Filter;
    private static readonly UpdateDefinitionBuilder<InsightDocument> U = Builders<InsightDocument>.Update;

    /// <summary>A claim lasts this long unless the caller asks for something else.</summary>
    private static readonly TimeSpan DefaultClaim = TimeSpan.FromMinutes(30);

    private IMongoCollection<InsightDocument> Insights => mongo.Collection<InsightDocument>("insights");
    private IMongoCollection<BsonDocument> Raw => mongo.Collection<BsonDocument>("insights");

    // ===============================================================================
    //  Indexes
    // ===============================================================================

    public async Task EnsureIndexesAsync(CancellationToken ct)
    {
        var k = Builders<InsightDocument>.IndexKeys;
        try
        {
            await Insights.Indexes.CreateManyAsync(
            [
                new CreateIndexModel<InsightDocument>(k.Ascending(x => x.Slug),
                    new CreateIndexOptions { Name = "rr_insights_slug_unique", Unique = true }),

                // The mobile feed: published lessons by date.
                new CreateIndexModel<InsightDocument>(
                    k.Ascending(x => x.Status).Ascending(x => x.PublishDate),
                    new CreateIndexOptions { Name = "rr_insights_status_publishDate" }),

                new CreateIndexModel<InsightDocument>(
                    k.Ascending(x => x.Vendor).Ascending(x => x.PublishDate),
                    new CreateIndexOptions { Name = "rr_insights_vendor_publishDate" }),

                // Finding lapsed claims without a collection scan.
                new CreateIndexModel<InsightDocument>(
                    k.Ascending(x => x.Status).Ascending(x => x.ClaimExpiresAt),
                    new CreateIndexOptions { Name = "rr_insights_status_claimExpiresAt" })
            ], ct);
        }
        catch (MongoCommandException e)
        {
            // An index that already exists with different options is not worth refusing to start for.
            log.LogWarning(e, "Could not create the rr_insights indexes.");
        }
    }

    // ===============================================================================
    //  Reading
    // ===============================================================================

    public async Task<InsightPage> ListAsync(InsightQuery query, CancellationToken ct)
    {
        var page = Math.Max(query.Page, 1);
        var size = Math.Clamp(query.PageSize, 1, 200);

        var facet = new BsonDocument("$facet", new BsonDocument
        {
            ["items"] = new BsonArray
            {
                new BsonDocument("$sort", Sort(query)),
                new BsonDocument("$skip", (page - 1) * size),
                new BsonDocument("$limit", size),
                // Deliberately narrow: no content, and nothing internal.
                new BsonDocument("$project", new BsonDocument
                {
                    ["slug"] = 1, ["vendor"] = 1, ["vendorLabel"] = 1, ["product"] = 1, ["title"] = 1,
                    ["publishDate"] = 1, ["durationSeconds"] = 1, ["durationLabel"] = 1,
                    ["status"] = 1, ["template"] = 1, ["updatedAt"] = 1, ["version"] = 1,
                    ["claimExpiresAt"] = 1,
                    // $type of a field that is not there returns the STRING "missing", and in
                    // BSON order a string sorts above null, so comparing it with $gt against null
                    // was true for every lesson including the ones with no content at all. A
                    // brief straight from create_insight showed Has content in the Lessons list.
                    // Compare against the sentinel the operator actually returns instead.
                    ["hasContent"] = new BsonDocument("$ne", new BsonArray
                        { new BsonDocument("$type", "$content"), "missing" })
                })
            },
            ["byStatus"] = new BsonArray
            {
                new BsonDocument("$group", new BsonDocument { ["_id"] = "$status", ["n"] = new BsonDocument("$sum", 1) })
            },
            ["vendors"] = new BsonArray
            {
                new BsonDocument("$group", new BsonDocument { ["_id"] = "$vendor" }),
                new BsonDocument("$count", "n")
            },
            ["total"] = new BsonArray { new BsonDocument("$count", "n") }
        });

        PipelineDefinition<BsonDocument, BsonDocument> pipeline =
            new BsonDocument[] { new("$match", Match(query)), facet };

        var result = await Raw.Aggregate(pipeline, cancellationToken: ct).FirstOrDefaultAsync(ct);
        return ReadPage(result, page, size);
    }

    public async Task<InsightDetail?> GetAsync(string id, CancellationToken ct)
    {
        var doc = await FindAsync(id, ct);
        return doc is null ? null : Detail(doc);
    }

    // ===============================================================================
    //  Creating and updating
    // ===============================================================================

    public async Task<InsightWriteResult> CreateAsync(InsightRequest request, CancellationToken ct)
    {
        var check = await CheckReferencesAsync(request, ct);
        if (check is not null) return check;

        var now = DateTime.UtcNow;
        var doc = new InsightDocument
        {
            Slug = await UniqueSlugAsync(request.Slug, request.Vendor, request.Title, null, ct),
            Status = LessonStatuses.Store(LessonStatus.Draft),
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };
        ApplyTo(doc, request);

        if (doc.Content is not null)
        {
            var problems = templates.Validate(doc.Template, doc.Content);
            if (problems.Count > 0) return InsightWriteResult.BadContent(problems.Select(x => x.ToString()));
        }

        try
        {
            await Insights.InsertOneAsync(doc, cancellationToken: ct);
        }
        catch (MongoWriteException e) when (e.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            return InsightWriteResult.Fail(InsightWriteStatus.SlugTaken,
                $"Another lesson already uses the slug \"{doc.Slug}\".", nameof(InsightRequest.Slug));
        }

        return InsightWriteResult.Ok(Detail(doc));
    }

    public async Task<InsightWriteResult> UpdateAsync(string id, InsightRequest request, CancellationToken ct)
    {
        var doc = await FindAsync(id, ct);
        if (doc is null) return NotFound();

        var conflict = CheckVersion(doc, request.Version);
        if (conflict is not null) return conflict;

        var check = await CheckReferencesAsync(request, ct);
        if (check is not null) return check;

        // Keep the stored slug unless a different one was actually asked for.
        if (!string.IsNullOrWhiteSpace(request.Slug) && request.Slug != doc.Slug)
            doc.Slug = await UniqueSlugAsync(request.Slug, request.Vendor, request.Title, doc.Id, ct);

        ApplyTo(doc, request);

        if (doc.Content is not null)
        {
            var problems = templates.Validate(doc.Template, doc.Content);
            if (problems.Count > 0) return InsightWriteResult.BadContent(problems.Select(x => x.ToString()));
        }

        return await SaveAsync(doc, request.Version, ct);
    }

    public async Task<InsightWriteResult> DeleteAsync(string id, CancellationToken ct)
    {
        var doc = await FindAsync(id, ct);
        if (doc is null) return NotFound();

        if (!LessonStatuses.CanDelete(doc.State))
            return InsightWriteResult.Fail(InsightWriteStatus.DeleteNeedsDraft,
                $"\"{doc.Title}\" is {LessonStatuses.Label(doc.State)}, so it cannot be deleted. " +
                "Only a draft can be deleted; withdraw a published lesson instead.");

        await Insights.DeleteOneAsync(F.Eq(x => x.Id, doc.Id), ct);
        return new InsightWriteResult { Status = InsightWriteStatus.Ok };
    }

    public async Task<InsightWriteResult> DuplicateAsync(string id, CancellationToken ct)
    {
        var source = await FindAsync(id, ct);
        if (source is null) return NotFound();

        var now = DateTime.UtcNow;
        var copy = new InsightDocument
        {
            Slug = await UniqueSlugAsync(null, source.Vendor, source.Title + " copy", null, ct),
            Vendor = source.Vendor,
            VendorLabel = source.VendorLabel,
            Product = source.Product,
            Title = source.Title + " (copy)",
            PublicDescription = source.PublicDescription,
            PrivateInstructions = source.PrivateInstructions,
            DurationSeconds = source.DurationSeconds,
            DurationLabel = InsightDuration.Label(source.DurationSeconds),
            MinAppVersion = source.MinAppVersion,
            Template = source.Template,
            Content = source.Content?.DeepClone().AsBsonDocument,
            Body = source.Body is null ? null : [.. source.Body],
            Further = source.Further is null ? null
                : new FurtherReading { Label = source.Further.Label, Url = source.Further.Url },
            PublishToWeb = source.PublishToWeb,
            Narration = source.Narration is null ? null : new Narration
            {
                Url = source.Narration.Url,
                DurationSeconds = source.Narration.DurationSeconds,
                Anchors = [.. source.Narration.Anchors.Select(a => new NarrationAnchor { Audio = a.Audio, Animation = a.Animation })]
            },

            // A copy starts clean: it is not approved, not published and carries no history.
            Status = LessonStatuses.Store(LessonStatus.Draft),
            PublishDate = null,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };

        await Insights.InsertOneAsync(copy, cancellationToken: ct);
        return InsightWriteResult.Ok(Detail(copy));
    }

    // ===============================================================================
    //  The editorial workflow
    // ===============================================================================

    public async Task<InsightWriteResult> MoveAsync(
        string id, LessonStatus to, InsightActionRequest request, CancellationToken ct,
        Actor actor = Actor.Administrator)
    {
        var doc = await FindAsync(id, ct);
        if (doc is null) return NotFound();

        var conflict = CheckVersion(doc, request.Version);
        if (conflict is not null) return conflict;

        var from = doc.State;
        if (!LessonWorkflow.CanMove(from, to, actor))
            return InsightWriteResult.Fail(InsightWriteStatus.TransitionNotAllowed,
                LessonWorkflow.Explain(from, to, Actor.Administrator));

        var now = DateTime.UtcNow;

        switch (to)
        {
            case LessonStatus.Pending:
                if (string.IsNullOrWhiteSpace(doc.Template) || !templates.Knows(doc.Template))
                    return InsightWriteResult.Fail(InsightWriteStatus.UnknownTemplate,
                        "Choose an animation template before submitting the lesson for generation.",
                        nameof(InsightRequest.Template));
                if (string.IsNullOrWhiteSpace(doc.PrivateInstructions))
                    return InsightWriteResult.Fail(InsightWriteStatus.Invalid,
                        "Write the private instructions before submitting: they are the brief.",
                        nameof(InsightRequest.PrivateInstructions));

                // Clearing the claim matters when an administrator pulls a stuck job back.
                doc.GenerationError = null;
                ClearClaim(doc);
                break;

            case LessonStatus.ChangesRequested:
                if (string.IsNullOrWhiteSpace(request.RevisionInstructions))
                    return InsightWriteResult.Fail(InsightWriteStatus.Invalid,
                        "Say what needs to change.", nameof(InsightActionRequest.RevisionInstructions));
                doc.RevisionInstructions = request.RevisionInstructions!.Trim();
                doc.ReviewedAt = now;
                break;

            case LessonStatus.Approved:
                var problems = templates.Validate(doc.Template, doc.Content);
                if (problems.Count > 0) return InsightWriteResult.BadContent(problems.Select(x => x.ToString()));
                if (doc.Body is null || doc.Body.Count == 0)
                    return InsightWriteResult.Fail(InsightWriteStatus.Invalid,
                        "A lesson needs at least one teaching paragraph before it can be approved.");
                doc.ReviewedAt = now;
                doc.ApprovedAt = now;
                doc.RevisionInstructions = null;
                break;

            case LessonStatus.Scheduled:
                if (request.PublishDate is null)
                    return InsightWriteResult.Fail(InsightWriteStatus.Invalid,
                        "Give the date the lesson should go live.", nameof(InsightActionRequest.PublishDate));
                if (request.PublishDate <= now)
                    return InsightWriteResult.Fail(InsightWriteStatus.Invalid,
                        "A scheduled lesson must go live in the future. To publish it now, use Publish.",
                        nameof(InsightActionRequest.PublishDate));
                doc.PublishDate = request.PublishDate;
                break;

            case LessonStatus.Published:
                doc.PublishDate = request.PublishDate ?? doc.PublishDate ?? now;
                break;

            case LessonStatus.Failed:
                doc.GenerationError ??= "Marked as failed by an administrator.";
                ClearClaim(doc);
                break;

            case LessonStatus.Draft:
                ClearClaim(doc);
                break;
        }

        doc.Status = LessonStatuses.Store(to);
        return await SaveAsync(doc, request.Version, ct);
    }

    // ===============================================================================
    //  Content generation
    // ===============================================================================

    public async Task<List<GenerationBrief>> QueueAsync(LessonStatus status, int limit, CancellationToken ct)
    {
        var docs = await Insights
            .Find(F.Eq(x => x.Status, LessonStatuses.Store(status)))
            .SortBy(x => x.UpdatedAt)
            .Limit(Math.Clamp(limit, 1, 100))
            .ToListAsync(ct);

        return [.. docs.Select(Brief)];
    }

    public async Task<GenerationBrief?> BriefAsync(string id, CancellationToken ct)
    {
        var doc = await FindAsync(id, ct);
        return doc is null ? null : Brief(doc);
    }

    public async Task<InsightWriteResult> ClaimAsync(string id, ClaimRequest request, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out var oid)) return NotFound();

        var now = DateTime.UtcNow;
        var expires = now.Add(request.Minutes is int m ? TimeSpan.FromMinutes(m) : DefaultClaim);

        // The whole point: the filter requires the lesson to still be Pending, and findOneAndUpdate
        // is atomic, so of two generators racing exactly one gets a document back.
        var claimed = await Insights.FindOneAndUpdateAsync(
            F.Eq(x => x.Id, oid) & F.Eq(x => x.Status, LessonStatuses.Store(LessonStatus.Pending)),
            U.Set(x => x.Status, LessonStatuses.Store(LessonStatus.Generating))
             .Set(x => x.ClaimedBy, request.ClaimedBy.Trim())
             .Set(x => x.ClaimedAt, now)
             .Set(x => x.ClaimExpiresAt, expires)
             .Set(x => x.UpdatedAt, now)
             .Unset(x => x.GenerationError)
             .Inc(x => x.Version, 1),
            new FindOneAndUpdateOptions<InsightDocument> { ReturnDocument = ReturnDocument.After },
            ct);

        if (claimed is not null) return InsightWriteResult.Ok(Detail(claimed));

        // It either does not exist or somebody else got there first; say which.
        var existing = await FindAsync(id, ct);
        if (existing is null) return NotFound();

        return InsightWriteResult.Fail(InsightWriteStatus.ClaimLost,
            existing.State is LessonStatus.Generating
                ? $"\"{existing.Title}\" was claimed by {existing.ClaimedBy ?? "another generator"} already."
                : $"\"{existing.Title}\" is {LessonStatuses.Label(existing.State)}, not Pending, so it cannot be claimed.");
    }

    public async Task<InsightWriteResult> SubmitAsync(string id, GenerationSubmission submission, CancellationToken ct)
    {
        var doc = await FindAsync(id, ct);
        if (doc is null) return NotFound();

        var held = CheckClaim(doc, submission.ClaimedBy);
        if (held is not null) return held;

        if (!LessonWorkflow.CanMove(doc.State, LessonStatus.AwaitingReview, Actor.Generator))
            return InsightWriteResult.Fail(InsightWriteStatus.TransitionNotAllowed,
                LessonWorkflow.Explain(doc.State, LessonStatus.AwaitingReview, Actor.Generator));

        if (!templates.Knows(submission.Template))
            return InsightWriteResult.Fail(InsightWriteStatus.UnknownTemplate,
                $"\"{submission.Template}\" is not a template this API knows.",
                nameof(GenerationSubmission.Template));

        var content = ToBson(submission.Content);
        var problems = templates.Validate(submission.Template, content);
        if (problems.Count > 0) return InsightWriteResult.BadContent(problems.Select(x => x.ToString()));

        // Keep what was there before this submission replaces it.
        await revisions.RecordAsync(doc, ct);

        var now = DateTime.UtcNow;
        doc.Template = submission.Template.Trim();
        doc.Content = content;
        doc.Body = [.. submission.Body.Select(x => x.Trim())];
        doc.Further = submission.Further is null ? null
            : new FurtherReading { Label = submission.Further.Label.Trim(), Url = submission.Further.Url.Trim() };

        if (submission.DurationSeconds is int seconds)
        {
            doc.DurationSeconds = seconds;
            doc.DurationLabel = InsightDuration.Label(seconds);
        }

        doc.Status = LessonStatuses.Store(LessonStatus.AwaitingReview);
        doc.GeneratedAt = now;
        doc.GenerationError = null;
        ClearClaim(doc);

        return await SaveAsync(doc, null, ct);
    }

    public async Task<InsightWriteResult> ReportFailureAsync(string id, FailureReport report, CancellationToken ct)
    {
        var doc = await FindAsync(id, ct);
        if (doc is null) return NotFound();

        var held = CheckClaim(doc, report.ClaimedBy);
        if (held is not null) return held;

        if (!LessonWorkflow.CanMove(doc.State, LessonStatus.Failed, Actor.Generator))
            return InsightWriteResult.Fail(InsightWriteStatus.TransitionNotAllowed,
                LessonWorkflow.Explain(doc.State, LessonStatus.Failed, Actor.Generator));

        doc.Status = LessonStatuses.Store(LessonStatus.Failed);
        doc.GenerationError = report.Error.Trim();
        ClearClaim(doc);

        return await SaveAsync(doc, null, ct);
    }

    public async Task<int> RecoverAbandonedAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var result = await Insights.UpdateManyAsync(
            F.Eq(x => x.Status, LessonStatuses.Store(LessonStatus.Generating)) &
            F.Lt(x => x.ClaimExpiresAt, now),
            U.Set(x => x.Status, LessonStatuses.Store(LessonStatus.Pending))
             .Set(x => x.UpdatedAt, now)
             .Set(x => x.GenerationError, "The generator stopped responding, so the lesson went back in the queue.")
             .Unset(x => x.ClaimedBy)
             .Unset(x => x.ClaimedAt)
             .Unset(x => x.ClaimExpiresAt)
             .Inc(x => x.Version, 1),
            cancellationToken: ct);

        var n = (int)result.ModifiedCount;
        if (n > 0) log.LogInformation("Recovered {Count} abandoned lesson generation job(s).", n);
        return n;
    }

    // ===============================================================================
    //  Shared plumbing
    // ===============================================================================

    private async Task<InsightDocument?> FindAsync(string id, CancellationToken ct) =>
        ObjectId.TryParse(id, out var oid)
            ? await Insights.Find(F.Eq(x => x.Id, oid)).FirstOrDefaultAsync(ct)
            : null;

    private static InsightWriteResult NotFound() =>
        InsightWriteResult.Fail(InsightWriteStatus.NotFound, "There is no lesson with that id.");

    private static InsightWriteResult? CheckVersion(InsightDocument doc, int? expected)
    {
        var current = doc.Version ?? 0;
        if (expected is null || expected == current) return null;

        return InsightWriteResult.Fail(InsightWriteStatus.VersionConflict,
            $"This lesson has been saved by someone else since you opened it (you have version " +
            $"{expected}, the stored one is {current}). Reload it so you do not overwrite their work.");
    }

    private static InsightWriteResult? CheckClaim(InsightDocument doc, string claimedBy)
    {
        if (string.IsNullOrWhiteSpace(doc.ClaimedBy))
            return InsightWriteResult.Fail(InsightWriteStatus.ClaimLost,
                "Nobody holds this lesson. Claim it before submitting.");

        if (!string.Equals(doc.ClaimedBy, claimedBy.Trim(), StringComparison.Ordinal))
            return InsightWriteResult.Fail(InsightWriteStatus.ClaimLost,
                $"This lesson is held by {doc.ClaimedBy}, not {claimedBy}.");

        if (doc.ClaimExpiresAt is DateTime expiry && expiry < DateTime.UtcNow)
            return InsightWriteResult.Fail(InsightWriteStatus.ClaimLost,
                "The claim lapsed and the lesson went back in the queue. Claim it again.");

        return null;
    }

    private static void ClearClaim(InsightDocument doc)
    {
        doc.ClaimedBy = null;
        doc.ClaimedAt = null;
        doc.ClaimExpiresAt = null;
    }

    private async Task<InsightWriteResult?> CheckReferencesAsync(InsightRequest request, CancellationToken ct)
    {
        var slug = request.Vendor.Trim().ToLowerInvariant();
        var vendor = (await vendors.ListAsync(ct)).FirstOrDefault(v =>
            string.Equals(v.Slug, slug, StringComparison.OrdinalIgnoreCase));

        if (vendor is null)
            return InsightWriteResult.Fail(InsightWriteStatus.UnknownVendor,
                $"\"{request.Vendor}\" is not a vendor.", nameof(InsightRequest.Vendor));

        if (!string.IsNullOrWhiteSpace(request.Template) && !templates.Knows(request.Template))
            return InsightWriteResult.Fail(InsightWriteStatus.UnknownTemplate,
                $"\"{request.Template}\" is not a template this API knows. " +
                $"Known templates: {string.Join(", ", templates.All.Select(t => t.Name).Order())}.",
                nameof(InsightRequest.Template));

        return null;
    }

    /// <summary>Copies a request onto a document. Null means "leave it alone".</summary>
    private void ApplyTo(InsightDocument doc, InsightRequest r)
    {
        doc.Vendor = r.Vendor.Trim().ToLowerInvariant();
        doc.VendorLabel = vendors.ListAsync(CancellationToken.None).GetAwaiter().GetResult()
            .FirstOrDefault(v => string.Equals(v.Slug, doc.Vendor, StringComparison.OrdinalIgnoreCase))?.Name
            ?? doc.VendorLabel;

        doc.Title = r.Title.Trim();
        if (r.Product is not null) doc.Product = Blank(r.Product);
        if (r.PublicDescription is not null) doc.PublicDescription = Blank(r.PublicDescription);
        if (r.PrivateInstructions is not null) doc.PrivateInstructions = Blank(r.PrivateInstructions);
        if (r.MinAppVersion is not null) doc.MinAppVersion = r.MinAppVersion;
        if (r.Template is not null) doc.Template = Blank(r.Template);
        doc.PublishDate = r.PublishDate ?? doc.PublishDate;

        if (r.DurationSeconds is int seconds)
        {
            doc.DurationSeconds = seconds;
            // Always derived, never typed in by hand.
            doc.DurationLabel = InsightDuration.Label(seconds);
        }

        if (r.Content is not null) doc.Content = ToBson(r.Content);
        if (r.Body is not null) doc.Body = [.. r.Body.Select(x => x.Trim()).Where(x => x.Length > 0)];

        if (r.Further is not null)
            doc.Further = string.IsNullOrWhiteSpace(r.Further.Url) ? null
                : new FurtherReading { Label = r.Further.Label.Trim(), Url = r.Further.Url.Trim() };

        // A plain bool, so it is whatever the form posted: an unticked checkbox posts false and
        // means false. There is no "leave it alone" state to preserve, which is the right shape
        // for a checkbox and the wrong shape for the nullable fields above it.
        doc.PublishToWeb = r.PublishToWeb;

        // Null leaves the recording alone; an empty URL removes it. The same shape the further
        // reading uses, so there is one rule for "clear this" on the form rather than two.
        if (r.Narration is not null)
            doc.Narration = string.IsNullOrWhiteSpace(r.Narration.Url) ? null : new Narration
            {
                Url = r.Narration.Url.Trim(),
                DurationSeconds = r.Narration.DurationSeconds,
                // Sorted here rather than trusted from the caller: the player walks them in
                // order and an out-of-order pair would map time backwards.
                Anchors = [.. r.Narration.Anchors
                    .Select(a => new NarrationAnchor { Audio = a.Audio, Animation = a.Animation })
                    .OrderBy(a => a.Audio)]
            };
    }

    /// <summary>
    /// Writes the document back, bumping its version. When the caller told us which version it
    /// loaded, that is part of the filter, so a concurrent save is caught at the database rather
    /// than by the earlier read.
    /// </summary>
    private async Task<InsightWriteResult> SaveAsync(InsightDocument doc, int? expected, CancellationToken ct)
    {
        var current = doc.Version ?? 0;
        doc.UpdatedAt = DateTime.UtcNow;
        doc.Version = current + 1;

        var filter = F.Eq(x => x.Id, doc.Id);
        if (expected is not null)
            filter &= F.Or(F.Eq(x => x.Version, expected), F.Exists(x => x.Version, false));

        var update = U
            .Set(x => x.Slug, doc.Slug)
            .Set(x => x.Vendor, doc.Vendor)
            .Set(x => x.Title, doc.Title)
            .Set(x => x.Status, doc.Status)
            .Set(x => x.UpdatedAt, doc.UpdatedAt)
            .Set(x => x.Version, doc.Version)
            .Set(x => x.VendorLabel, doc.VendorLabel)
            .Set(x => x.Product, doc.Product)
            .Set(x => x.PublicDescription, doc.PublicDescription)
            .Set(x => x.PrivateInstructions, doc.PrivateInstructions)
            .Set(x => x.RevisionInstructions, doc.RevisionInstructions)
            .Set(x => x.PublishDate, doc.PublishDate)
            .Set(x => x.DurationSeconds, doc.DurationSeconds)
            .Set(x => x.DurationLabel, doc.DurationLabel)
            .Set(x => x.MinAppVersion, doc.MinAppVersion)
            .Set(x => x.Template, doc.Template)
            .Set(x => x.Body, doc.Body)
            .Set(x => x.Further, doc.Further)
            .Set(x => x.PublishToWeb, doc.PublishToWeb)
            .Set(x => x.Narration, doc.Narration)
            .Set(x => x.CreatedAt, doc.CreatedAt ?? doc.UpdatedAt)
            .Set(x => x.GeneratedAt, doc.GeneratedAt)
            .Set(x => x.ReviewedAt, doc.ReviewedAt)
            .Set(x => x.ApprovedAt, doc.ApprovedAt)
            .Set(x => x.GenerationError, doc.GenerationError)
            .Set(x => x.ClaimedBy, doc.ClaimedBy)
            .Set(x => x.ClaimedAt, doc.ClaimedAt)
            .Set(x => x.ClaimExpiresAt, doc.ClaimExpiresAt);

        // content is set or removed, never set to null. $set of a null BsonDocument stores the
        // driver's own { _csharpnull: true } sentinel, which is neither absent nor BSON null: it
        // passes an Exists check, reaches the app as an object the renderer cannot read, and is
        // plain junk in the database. A lesson with no animation yet simply has no content field,
        // which is what a brief waiting to be generated looks like.
        update = doc.Content is null
            ? update.Unset(x => x.Content)
            : update.Set(x => x.Content, doc.Content);

        try
        {
            var saved = await Insights.FindOneAndUpdateAsync(filter, update,
                new FindOneAndUpdateOptions<InsightDocument> { ReturnDocument = ReturnDocument.After }, ct);

            if (saved is not null) return InsightWriteResult.Ok(Detail(saved));
        }
        catch (MongoCommandException e) when (e.CodeName == "DuplicateKey" || e.Code == 11000)
        {
            return InsightWriteResult.Fail(InsightWriteStatus.SlugTaken,
                $"Another lesson already uses the slug \"{doc.Slug}\".", nameof(InsightRequest.Slug));
        }

        // Nothing matched: either it went away, or its version moved while we were working.
        var fresh = await Insights.Find(F.Eq(x => x.Id, doc.Id)).FirstOrDefaultAsync(ct);
        if (fresh is null) return NotFound();
        return CheckVersion(fresh, expected) ?? NotFound();
    }

    /// <summary>
    /// The slug for a lesson. An explicit one is taken as asked, cleaned; otherwise it is made
    /// from the vendor and the title, which is what the Lesson Editor's own box does as you type.
    ///
    /// <para>
    /// The vendor prefix is here because it was missing: the Editor wrote f5-understanding-oneconnect
    /// and this wrote understanding-oneconnect, so the same lesson got a different name depending on
    /// whether a person typed it or the MCP created it. Every slug in rr_insights carries the
    /// vendor, so the convention was the Editor's and this one was wrong.
    /// </para>
    /// </summary>
    private async Task<string> UniqueSlugAsync(
        string? wanted, string? vendor, string title, ObjectId? ignore, CancellationToken ct)
    {
        var baseSlug = LessonSlug.From(wanted, vendor, title);

        var candidate = baseSlug;
        for (var n = 2; n < 200; n++)
        {
            var clash = F.Eq(x => x.Slug, candidate);
            if (ignore is ObjectId id) clash &= F.Ne(x => x.Id, id);
            if (await Insights.Find(clash).Limit(1).FirstOrDefaultAsync(ct) is null) return candidate;
            candidate = $"{baseSlug}-{n}";
        }
        return $"{baseSlug}-{ObjectId.GenerateNewId()}";
    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // ---- filters and sorting ------------------------------------------------------

    private static BsonDocument Match(InsightQuery q)
    {
        var and = new BsonArray();

        if (!string.IsNullOrWhiteSpace(q.Vendor))
            and.Add(new BsonDocument("vendor", q.Vendor.Trim().ToLowerInvariant()));

        if (!string.IsNullOrWhiteSpace(q.Product))
            and.Add(new BsonDocument("product", q.Product.Trim()));

        if (!string.IsNullOrWhiteSpace(q.Status))
            and.Add(new BsonDocument("status", q.Status.Trim()));

        if (q.Date is { } day)
        {
            var from = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            and.Add(new BsonDocument("publishDate",
                new BsonDocument { ["$gte"] = from, ["$lt"] = from.AddDays(1) }));
        }

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var safe = System.Text.RegularExpressions.Regex.Escape(q.Search.Trim());
            var like = new BsonRegularExpression(safe, "i");
            and.Add(new BsonDocument("$or", new BsonArray
            {
                new BsonDocument("title", like),
                new BsonDocument("slug", like),
                new BsonDocument("product", like)
            }));
        }

        // Nothing is added unless a value was supplied, so an empty query matches every lesson.
        return and.Count == 0 ? [] : new BsonDocument("$and", and);
    }

    private static BsonDocument Sort(InsightQuery q)
    {
        var field = q.Sort?.Trim().ToLowerInvariant() switch
        {
            "title" => "title",
            "updatedat" or "updated" => "updatedAt",
            "status" => "status",
            "vendor" => "vendor",
            _ => "publishDate"
        };
        var direction = q.Descending ? -1 : 1;
        return new BsonDocument { [field] = direction, ["_id"] = direction };
    }

    private static InsightPage ReadPage(BsonDocument? result, int page, int size)
    {
        var output = new InsightPage { Page = page, PageSize = size };
        foreach (var s in LessonStatuses.All) output.Summary.ByStatus[LessonStatuses.Store(s)] = 0;
        if (result is null) return output;

        var now = DateTime.UtcNow;
        foreach (var d in result["items"].AsBsonArray.Select(x => x.AsBsonDocument))
        {
            var expires = d.TryGetValue("claimExpiresAt", out var ce) && ce.IsValidDateTime
                ? ce.ToUniversalTime() : (DateTime?)null;

            output.Items.Add(new InsightSummary
            {
                Id = d.GetValue("_id", BsonNull.Value).ToString() ?? "",
                Slug = Text(d, "slug"),
                Vendor = Text(d, "vendor"),
                VendorLabel = Text(d, "vendorLabel"),
                Product = Text(d, "product"),
                Title = Text(d, "title"),
                PublishDate = d.TryGetValue("publishDate", out var pd) && pd.IsValidDateTime
                    ? pd.ToUniversalTime() : null,
                DurationSeconds = d.TryGetValue("durationSeconds", out var ds) && ds.IsNumeric ? ds.ToInt32() : null,
                DurationLabel = Text(d, "durationLabel"),
                Template = Text(d, "template"),
                Status = LessonStatuses.ReadOrDraft(Text(d, "status")),
                UpdatedAt = d.TryGetValue("updatedAt", out var ua) && ua.IsValidDateTime ? ua.ToUniversalTime() : null,
                Version = d.TryGetValue("version", out var v) && v.IsNumeric ? v.ToInt32() : 0,
                HasContent = d.TryGetValue("hasContent", out var hc) && hc.ToBoolean(),
                ClaimExpiresAt = expires,
                ClaimLapsed = expires is not null && expires < now
            });
        }

        var counts = output.Summary.ByStatus;
        var known = counts.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var g in result["byStatus"].AsBsonArray.Select(x => x.AsBsonDocument))
        {
            var stored = g["_id"].IsBsonNull ? "" : g["_id"].ToString() ?? "";
            var n = g["n"].ToInt64();
            var match = known.FirstOrDefault(k => string.Equals(k, stored, StringComparison.OrdinalIgnoreCase));

            // A document with no status at all reads as a draft, the same as everywhere else.
            if (match is not null) counts[match] += n;
            else if (stored.Length == 0) counts[LessonStatuses.Store(LessonStatus.Draft)] += n;
            else output.Summary.Other += n;
        }

        var vendorCount = result["vendors"].AsBsonArray;
        output.Summary.DistinctVendors = vendorCount.Count == 0 ? 0 : vendorCount[0].AsBsonDocument["n"].ToInt32();

        var total = result["total"].AsBsonArray;
        output.Total = total.Count == 0 ? 0 : total[0].AsBsonDocument["n"].ToInt64();
        output.Summary.TotalMatching = output.Total;
        return output;
    }

    private static string Text(BsonDocument d, string f) =>
        d.TryGetValue(f, out var v) && !v.IsBsonNull ? v.ToString() ?? "" : "";

    // ---- mapping out --------------------------------------------------------------

    private InsightDetail Detail(InsightDocument d)
    {
        var now = DateTime.UtcNow;
        return new InsightDetail
        {
            Id = d.Id.ToString(),
            Slug = d.Slug,
            Vendor = d.Vendor,
            VendorLabel = d.VendorLabel ?? "",
            Product = d.Product ?? "",
            Title = d.Title,
            PublicDescription = d.PublicDescription ?? "",
            PrivateInstructions = d.PrivateInstructions ?? "",
            RevisionInstructions = d.RevisionInstructions ?? "",
            PublishDate = d.PublishDate,
            DurationSeconds = d.DurationSeconds,
            DurationLabel = d.DurationLabel ?? InsightDuration.Label(d.DurationSeconds) ?? "",
            Status = d.State,
            MinAppVersion = d.MinAppVersion,
            Template = d.Template ?? "",
            Content = ToJson(d.Content),
            Body = d.Body ?? [],
            Further = d.Further is null ? null
                : new FurtherReadingDto { Label = d.Further.Label, Url = d.Further.Url },
            PublishToWeb = d.PublishToWeb,
            Narration = d.Narration is null ? null : new NarrationDto
            {
                Url = d.Narration.Url,
                DurationSeconds = d.Narration.DurationSeconds,
                Anchors = [.. d.Narration.Anchors.Select(a => new NarrationAnchorDto { Audio = a.Audio, Animation = a.Animation })]
            },
            CreatedAt = d.CreatedAt,
            UpdatedAt = d.UpdatedAt,
            GeneratedAt = d.GeneratedAt,
            ReviewedAt = d.ReviewedAt,
            ApprovedAt = d.ApprovedAt,
            Version = d.Version ?? 0,
            GenerationError = d.GenerationError ?? "",
            ClaimedBy = d.ClaimedBy ?? "",
            ClaimedAt = d.ClaimedAt,
            ClaimExpiresAt = d.ClaimExpiresAt,
            ClaimLapsed = d.ClaimExpiresAt is DateTime e && e < now,
            AllowedTransitions = [.. LessonWorkflow.Allowed(d.State, Actor.Administrator)],
            ContentProblems = d.Content is null ? []
                : [.. templates.Validate(d.Template, d.Content).Select(x => x.ToString())]
        };
    }

    private static GenerationBrief Brief(InsightDocument d) => new()
    {
        Id = d.Id.ToString(),
        Slug = d.Slug,
        Vendor = d.Vendor,
        VendorLabel = d.VendorLabel ?? "",
        Product = d.Product ?? "",
        Title = d.Title,
        PublicDescription = d.PublicDescription ?? "",
        PrivateInstructions = d.PrivateInstructions ?? "",
        RevisionInstructions = d.RevisionInstructions ?? "",
        DurationSeconds = d.DurationSeconds,
        Template = d.Template ?? "",
        Status = d.State,
        Version = d.Version ?? 0,
        Content = ToJson(d.Content),
        Body = d.Body ?? [],
        Further = d.Further is null ? null
            : new FurtherReadingDto { Label = d.Further.Label, Url = d.Further.Url },
        GenerationError = d.GenerationError ?? "",
        ClaimExpiresAt = d.ClaimExpiresAt
    };

    // ---- JSON <-> BSON, keeping numbers exact -------------------------------------

    /// <summary>
    /// Relaxed extended JSON in both directions, so a double stays a double and 47.5 does not come
    /// back as 47 or as 47.500000000000004.
    /// </summary>
    internal static BsonDocument? ToBson(JsonNode? node) =>
        node is null ? null : BsonDocument.Parse(node.ToJsonString());

    internal static JsonNode? ToJson(BsonDocument? doc) =>
        doc is null ? null : JsonNode.Parse(doc.ToJson(new JsonWriterSettings { OutputMode = JsonOutputMode.RelaxedExtendedJson }));
}
