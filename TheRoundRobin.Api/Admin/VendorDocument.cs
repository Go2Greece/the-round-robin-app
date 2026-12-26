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

    [BsonElement("updatedAt")]
    [BsonIgnoreIfNull]
    public DateTime? UpdatedAt { get; set; }
}
