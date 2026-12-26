using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// A document in rr_alerts. Element names and casing are exactly what is already stored, so the
/// mobile endpoints keep serving the same JSON. Fields added by this module are all optional, so a
/// legacy document still reads.
/// </summary>
[BsonIgnoreExtraElements]
public sealed class AlertDocument
{
    [BsonId] public ObjectId Id { get; set; }

    /// <summary>The app's identifier for an alert: it becomes <c>_id</c> in the mobile payload.</summary>
    [BsonElement("slug")] public string Slug { get; set; } = "";

    [BsonElement("type")] public string Type { get; set; } = "news";

    /// <summary>UPPER-CASE, or null for news. The app puts it in a class attribute.</summary>
    [BsonElement("severity")] [BsonIgnoreIfNull] public string? Severity { get; set; }

    [BsonElement("organisation")] public string Organisation { get; set; } = "";
    [BsonElement("title")] public string Title { get; set; } = "";
    [BsonElement("summary")] public string Summary { get; set; } = "";

    /// <summary>Absent on legacy documents, which were shown to everyone; absent is read as true.</summary>
    [BsonElement("allVendors")] [BsonIgnoreIfNull] public bool? AllVendors { get; set; }

    [BsonElement("vendors")] [BsonIgnoreIfNull] public List<string>? Vendors { get; set; }

    [BsonElement("status")] public string Status { get; set; } = "draft";

    [BsonElement("sendPush")] [BsonIgnoreIfNull] public bool? SendPush { get; set; }

    [BsonElement("publishedAt")] [BsonIgnoreIfNull] public DateTime? PublishedAt { get; set; }
    [BsonElement("expiresAt")] [BsonIgnoreIfNull] public DateTime? ExpiresAt { get; set; }
    [BsonElement("createdAt")] [BsonIgnoreIfNull] public DateTime? CreatedAt { get; set; }
    [BsonElement("updatedAt")] [BsonIgnoreIfNull] public DateTime? UpdatedAt { get; set; }

    [BsonElement("detail")] [BsonIgnoreIfNull] public AlertDetail? Detail { get; set; }
}

/// <summary>The structured body the app renders under the headline. Shape unchanged.</summary>
[BsonIgnoreExtraElements]
public sealed class AlertDetail
{
    /// <summary>A human-written date line, e.g. "Thu 24 Dec 2026, 09:42". The app prints it as given.</summary>
    [BsonElement("published")] [BsonIgnoreIfNull] public string? Published { get; set; }

    [BsonElement("facts")] [BsonIgnoreIfNull] public List<AlertFact>? Facts { get; set; }
    [BsonElement("sections")] [BsonIgnoreIfNull] public List<AlertSection>? Sections { get; set; }
    [BsonElement("sources")] [BsonIgnoreIfNull] public List<string>? Sources { get; set; }
}

[BsonIgnoreExtraElements]
public sealed class AlertFact
{
    [BsonElement("label")] public string Label { get; set; } = "";
    [BsonElement("value")] public string Value { get; set; } = "";

    /// <summary>Only written when true, as in the existing documents.</summary>
    [BsonElement("mono")] [BsonIgnoreIfNull] public bool? Mono { get; set; }
}

[BsonIgnoreExtraElements]
public sealed class AlertSection
{
    [BsonElement("title")] public string Title { get; set; } = "";

    /// <summary>A prose section. Null when the section is a list of steps.</summary>
    [BsonElement("text")] [BsonIgnoreIfNull] public string? Text { get; set; }

    /// <summary>
    /// A numbered list. Must be absent, never an empty array: the app branches on
    /// <c>sec.steps ? ... : sec.text</c>, and in JavaScript an empty array is truthy, so an empty
    /// one would render an empty list in place of the prose.
    /// </summary>
    [BsonElement("steps")] [BsonIgnoreIfNull] public List<string>? Steps { get; set; }
}
