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
    /// <summary>
    /// Read as a raw value because it is not always a string. A document seeded by hand, or
    /// carried over from the app's bundled legal.js, stores sections and paragraphs as a nested
    /// object. Typed as string that threw a FormatException, and the list is unfiltered, so one
    /// such document returned 500 for the entire Legal Documents page.
    /// <para>Use <see cref="ContentText"/> to read it. Writes are always the flat string form.</para>
    /// </summary>
    [BsonElement("content")]
    [BsonIgnoreIfNull]
    public BsonValue? ContentRaw { get; set; }

    /// <summary>
    /// The content as the one string the rest of the system uses: a line beginning "## " is a
    /// section heading, a blank line separates paragraphs. A nested document is flattened into
    /// exactly that, so nothing is lost and nothing has to be migrated to be readable.
    /// </summary>
    [BsonIgnore]
    public string Content => Flatten(ContentRaw);

    private static string Flatten(BsonValue? value)
    {
        if (value is null || value.IsBsonNull) return "";
        if (value.IsString) return value.AsString;

        if (value is BsonDocument doc && doc.TryGetValue("sections", out var sections) && sections.IsBsonArray)
        {
            var parts = new List<string>();
            foreach (var section in sections.AsBsonArray.OfType<BsonDocument>())
            {
                if (section.TryGetValue("title", out var title) && title.IsString &&
                    !string.IsNullOrWhiteSpace(title.AsString))
                    parts.Add("## " + title.AsString);

                if (section.TryGetValue("paragraphs", out var paragraphs) && paragraphs.IsBsonArray)
                    parts.AddRange(paragraphs.AsBsonArray.Where(p => p.IsString).Select(p => p.AsString));
            }
            return string.Join("\n\n", parts);
        }

        // Some other shape: show it rather than fail, so an administrator can see what is stored.
        return value.ToString() ?? "";
    }

    [BsonElement("version")]
    public string Version { get; set; } = "";

    [BsonElement("effectiveDate")]
    [BsonIgnoreIfNull]
    public DateTime? EffectiveDate { get; set; }

    [BsonElement("updatedAt")]
    [BsonIgnoreIfNull]
    public DateTime? UpdatedAt { get; set; }
}
