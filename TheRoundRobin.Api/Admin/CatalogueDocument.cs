using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// A document in rr_products or rr_roles, typed. The element names and BSON types are exactly as
/// stored.
/// <para>
/// One class for both because they are the same thing: a short list of named slugs a lesson can be
/// tagged with, edited in the Admin, read nowhere else. Giving each its own document, store and
/// controller would be three files of copied code per catalogue and two places to fix every bug.
/// What differs between them is the collection they live in and the lesson field that refers to
/// them, and both of those are arguments.
/// </para>
/// <para>
/// Extra elements are ignored on read, and every write is a $set of the named fields only, so any
/// field this class does not know about survives untouched.
/// </para>
/// </summary>
[BsonIgnoreExtraElements]
public sealed class CatalogueDocument
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("slug")]
    public string Slug { get; set; } = "";

    [BsonElement("name")]
    public string Name { get; set; } = "";

    [BsonElement("sortOrder")]
    public int SortOrder { get; set; }

    [BsonElement("active")]
    public bool Active { get; set; }

    /// <summary>
    /// What this product or role is, for whoever is tagging a lesson with it. Optional, and
    /// absent rather than empty when the box is left blank.
    /// </summary>
    [BsonElement("description")]
    [BsonIgnoreIfNull]
    public string? Description { get; set; }

    [BsonElement("updatedAt")]
    [BsonIgnoreIfNull]
    public DateTime? UpdatedAt { get; set; }
}
