using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// A document in rr_vendors, typed. The element names and BSON types are exactly as stored.
/// <para>
/// Extra elements are ignored on read, and every write is a $set of the named fields only, so any
/// field this class does not know about survives untouched.
/// </para>
/// </summary>
[BsonIgnoreExtraElements]
public sealed class VendorDocument
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("slug")]
    public string Slug { get; set; } = "";

    [BsonElement("name")]
    public string Name { get; set; } = "";

    [BsonElement("label")]
    public string Label { get; set; } = "";

    [BsonElement("sortOrder")]
    public int SortOrder { get; set; }

    [BsonElement("active")]
    public bool Active { get; set; }

    /// <summary>
    /// Customer-facing: what this vendor is and what the lessons for it cover. Goes to the app.
    /// Optional, and absent on every vendor written before this existed.
    /// </summary>
    [BsonElement("publicDescription")]
    [BsonIgnoreIfNull]
    public string? PublicDescription { get; set; }

    /// <summary>
    /// Internal notes for administrators. NEVER leaves the administration API: see the allow-list
    /// in MongoContentStore, which is what keeps it out of the mobile vendor feed.
    /// </summary>
    [BsonElement("privateDescription")]
    [BsonIgnoreIfNull]
    public string? PrivateDescription { get; set; }

    [BsonElement("updatedAt")]
    [BsonIgnoreIfNull]
    public DateTime? UpdatedAt { get; set; }
}
