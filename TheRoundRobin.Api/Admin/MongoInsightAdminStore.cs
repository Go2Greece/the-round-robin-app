using MongoDB.Bson;
using MongoDB.Driver;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// rr_insights, read-only, for the dashboard. The page and the summary counts come from one
/// $facet aggregation, so adding counters costs no extra round trips and the counts are taken
/// over the whole matching set rather than the page.
/// </summary>
public sealed class MongoInsightAdminStore(MongoConnection mongo) : IInsightAdminStore
{
    private IMongoCollection<BsonDocument> Insights => mongo.Collection<BsonDocument>("insights");

    public async Task<InsightPage> ListAsync(InsightQuery query, CancellationToken ct)
    {
        var page = Math.Max(query.Page, 1);
        var size = Math.Clamp(query.PageSize, 1, 200);
        var match = Match(query);

        // One pass over the matched documents, split three ways: the page itself, the per-status
        // totals, and the distinct vendors. Mongo runs the facets over the same matched set.
        var facet = new BsonDocument("$facet", new BsonDocument
        {
            ["items"] = new BsonArray
            {
                new BsonDocument("$sort", new BsonDocument { ["publishDate"] = 1, ["_id"] = 1 }),
                new BsonDocument("$skip", (page - 1) * size),
                new BsonDocument("$limit", size),
                new BsonDocument("$project", new BsonDocument
                {
                    ["slug"] = 1, ["vendor"] = 1, ["vendorLabel"] = 1, ["product"] = 1,
                    ["title"] = 1, ["publishDate"] = 1, ["durationLabel"] = 1,
                    ["durationSeconds"] = 1, ["status"] = 1, ["template"] = 1
                })
            },
            ["byStatus"] = new BsonArray
            {
                new BsonDocument("$group", new BsonDocument
                {
                    ["_id"] = "$status",
                    ["n"] = new BsonDocument("$sum", 1)
                })
            },
            ["vendors"] = new BsonArray
            {
                new BsonDocument("$group", new BsonDocument { ["_id"] = "$vendor" }),
                new BsonDocument("$count", "n")
            },
            ["total"] = new BsonArray { new BsonDocument("$count", "n") }
        });

        PipelineDefinition<BsonDocument, BsonDocument> pipeline =
            new BsonDocument[] { new("$match", match), facet };

        var result = await Insights
            .Aggregate(pipeline, cancellationToken: ct)
            .FirstOrDefaultAsync(ct);

        return Read(result, page, size);
    }

    private static BsonDocument Match(InsightQuery query)
    {
        var and = new BsonArray();

        if (!string.IsNullOrWhiteSpace(query.Vendor))
            and.Add(new BsonDocument("vendor", query.Vendor.Trim().ToLowerInvariant()));

        if (!string.IsNullOrWhiteSpace(query.Status))
            and.Add(new BsonDocument("status", query.Status.Trim()));

        if (query.Date is { } day)
        {
            // The whole calendar day in UTC, whatever time a lesson carries.
            var from = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            and.Add(new BsonDocument("publishDate",
                new BsonDocument { ["$gte"] = from, ["$lt"] = from.AddDays(1) }));
        }

        // Nothing is added unless the caller supplied a value, so an empty query matches every
        // lesson: no vendor restriction, no date restriction, no status restriction.
        return and.Count == 0 ? [] : new BsonDocument("$and", and);
    }

    private static InsightPage Read(BsonDocument? result, int page, int size)
    {
        var output = new InsightPage { Page = page, PageSize = size };
        if (result is null) return Zeroed(output);

        foreach (var doc in result["items"].AsBsonArray.Select(x => x.AsBsonDocument))
            output.Items.Add(new InsightSummary
            {
                Id = doc.GetValue("_id", BsonNull.Value).ToString() ?? "",
                Slug = Text(doc, "slug"),
                Vendor = Text(doc, "vendor"),
                VendorLabel = Text(doc, "vendorLabel"),
                Product = Text(doc, "product"),
                Title = Text(doc, "title"),
                PublishDate = doc.TryGetValue("publishDate", out var d) && d.IsValidDateTime
                    ? d.ToUniversalTime() : null,
                DurationLabel = doc.TryGetValue("durationLabel", out var label) && !label.IsBsonNull
                    ? label.AsString
                    : doc.TryGetValue("durationSeconds", out var secs) && secs.IsNumeric
                        ? $"{secs.ToInt32()} sec" : "",
                Template = Text(doc, "template"),
                Status = Text(doc, "status")
            });

        // Every known status appears, so one with no matches reports zero rather than vanishing.
        var counts = output.Summary.ByStatus;
        foreach (var status in LessonStatuses.All) counts[LessonStatuses.Store(status)] = 0;

        var known = counts.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var group in result["byStatus"].AsBsonArray.Select(x => x.AsBsonDocument))
        {
            var stored = group["_id"].IsBsonNull ? "" : group["_id"].ToString() ?? "";
            var n = group["n"].ToInt64();

            var match = known.FirstOrDefault(k => string.Equals(k, stored, StringComparison.OrdinalIgnoreCase));
            if (match is not null) counts[match] += n;
            else output.Summary.Other += n;
        }

        var vendors = result["vendors"].AsBsonArray;
        output.Summary.DistinctVendors = vendors.Count == 0 ? 0 : vendors[0].AsBsonDocument["n"].ToInt32();

        var total = result["total"].AsBsonArray;
        output.Total = total.Count == 0 ? 0 : total[0].AsBsonDocument["n"].ToInt64();
        output.Summary.TotalMatching = output.Total;

        return output;
    }

    private static InsightPage Zeroed(InsightPage output)
    {
        foreach (var status in LessonStatuses.All)
            output.Summary.ByStatus[LessonStatuses.Store(status)] = 0;
        return output;
    }

    private static string Text(BsonDocument doc, string field) =>
        doc.TryGetValue(field, out var value) && !value.IsBsonNull ? value.ToString() ?? "" : "";
}
