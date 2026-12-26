using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// A document in rr_legal_documents, typed. Element names and BSON types are exactly as stored.
/// Extra elements are ignored on read, and the update is a $set of the editable fields only,
/// so anything else on the document survives.
/// </summary>
[BsonIgnoreExtraElements]
public sealed class LegalDocument
{
    [BsonId]
    public ObjectId Id { get; set; }

    /// <summary>Immutable. The app asks for a document by slug, for example "terms" or "privacy".</summary>
    [BsonElement("slug")]
    public string Slug { get; set; } = "";

    [BsonElement("title")]
    public string Title { get; set; } = "";

    /// <summary>
    /// The body as one string. A line beginning "## " is a section heading; blank lines separate
    /// paragraphs. That maps straight onto the sections and paragraphs the app renders, and means
    /// no HTML is ever stored or trusted.
    /// </summary>
    [BsonElement("content")]
    public string Content { get; set; } = "";

    [BsonElement("version")]
    public string Version { get; set; } = "";

    [BsonElement("effectiveDate")]
    [BsonIgnoreIfNull]
    public DateTime? EffectiveDate { get; set; }

    [BsonElement("updatedAt")]
    [BsonIgnoreIfNull]
    public DateTime? UpdatedAt { get; set; }
}
