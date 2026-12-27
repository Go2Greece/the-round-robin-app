using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TheRoundRobin.Api.Templates;

/// <summary>
/// One animation template, as it is stored in rr_templates.
///
/// <para>
/// Everything a template is now lives in this one document: the renderer the app runs, the styling
/// it needs, the JSON Schema that describes its content, and the cross-field rules a schema cannot
/// express. That is the whole point. While the renderer shipped inside the app and the rules were
/// compiled into the API, a new kind of diagram meant an app release AND an API deployment, and the
/// two halves could drift apart. One document means a new template is a new row.
/// </para>
/// </summary>
[BsonIgnoreExtraElements]
public sealed class TemplateDocument
{
    [BsonId, BsonIgnoreIfDefault] public ObjectId Id { get; set; }

    /// <summary>The value an insight's "template" field holds, e.g. "connection-flow".</summary>
    [BsonElement("name")] public string Name { get; set; } = "";

    /// <summary>A sentence for a template picker.</summary>
    [BsonElement("summary")] public string Summary { get; set; } = "";

    /// <summary>Bumped on every change, so a cached copy in the app can be checked cheaply.</summary>
    [BsonElement("version")] public int Version { get; set; } = 1;

    /// <summary>The renderer: the JavaScript that registers itself on RR.templates.</summary>
    [BsonElement("renderer")] public string Renderer { get; set; } = "";

    /// <summary>The styling the renderer needs, injected alongside it.</summary>
    [BsonElement("css")] public string Css { get; set; } = "";

    /// <summary>JSON Schema for the content object. Published to authors and used to validate.</summary>
    [BsonElement("schema")] public BsonDocument Schema { get; set; } = [];

    /// <summary>What a schema cannot say: references, orderings, and comparisons between fields.</summary>
    [BsonElement("rules")] public List<TemplateRule> Rules { get; set; } = [];

    /// <summary>Only "published" templates are offered to authors or sent to the app.</summary>
    [BsonElement("status")] public string Status { get; set; } = "published";

    [BsonElement("updatedAt"), BsonIgnoreIfNull] public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// One cross-field rule, stored as data rather than written as C#.
///
/// <para>
/// The vocabulary is deliberately small, and it is not arbitrary: every kind here exists because
/// one of the four templates already needed it. They are the checks that catch an animation which
/// breaks silently rather than loudly - a packet naming a client that does not exist, a packet
/// whose start equals its end so the renderer divides by zero, steps that do not ascend.
/// </para>
/// </summary>
[BsonIgnoreExtraElements]
public sealed class TemplateRule
{
    /// <summary>range, reference, compare, ascending, startsAt, noOverlap or countWhere.</summary>
    [BsonElement("kind")] public string Kind { get; set; } = "";

    /// <summary>Where it applies, e.g. "packets[].start". "[]" means every element.</summary>
    [BsonElement("path")] public string Path { get; set; } = "";

    /// <summary>What to tell an author when it fails, in a sentence they can act on.</summary>
    [BsonElement("message"), BsonIgnoreIfNull] public string? Message { get; set; }

    [BsonElement("min"), BsonIgnoreIfNull] public double? Min { get; set; }
    [BsonElement("max"), BsonIgnoreIfNull] public double? Max { get; set; }
    /// <summary>An upper bound read from the content itself, e.g. "duration".</summary>
    [BsonElement("maxPath"), BsonIgnoreIfNull] public string? MaxPath { get; set; }

    /// <summary>Literal values a reference may take besides the ids it points at.</summary>
    [BsonElement("allowed"), BsonIgnoreIfNull] public List<string>? Allowed { get; set; }
    /// <summary>Where the valid ids come from, e.g. "clients[].id".</summary>
    [BsonElement("fromPath"), BsonIgnoreIfNull] public string? FromPath { get; set; }

    [BsonElement("left"), BsonIgnoreIfNull] public string? Left { get; set; }
    [BsonElement("op"), BsonIgnoreIfNull] public string? Op { get; set; }
    [BsonElement("right"), BsonIgnoreIfNull] public string? Right { get; set; }

    /// <summary>For ascending: whether equal neighbours are a fault.</summary>
    [BsonElement("strict")] public bool Strict { get; set; }

    [BsonElement("value"), BsonIgnoreIfNull] public double? Value { get; set; }

    [BsonElement("start"), BsonIgnoreIfNull] public string? Start { get; set; }
    [BsonElement("end"), BsonIgnoreIfNull] public string? End { get; set; }

    [BsonElement("field"), BsonIgnoreIfNull] public string? Field { get; set; }
    [BsonElement("exactly"), BsonIgnoreIfNull] public int? Exactly { get; set; }
}
