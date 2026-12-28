using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// A lesson in rr_insights.
///
/// <para>
/// Every field the editorial workflow added is optional and carries
/// <see cref="BsonIgnoreIfNullAttribute"/>, so the documents already in the collection — which have
/// none of them — load without error and are not rewritten by being read. Nothing here migrates
/// anything: a document gains the new fields the first time it is saved.
/// </para>
/// <para>
/// <see cref="BsonIgnoreExtraElementsAttribute"/> means a field nobody has modelled survives a
/// round trip untouched, because writes are built as $set of named fields rather than a whole
/// document replacement.
/// </para>
/// </summary>
[BsonIgnoreExtraElements]
public sealed class InsightDocument
{
    [BsonId, BsonIgnoreIfDefault]
    public ObjectId Id { get; set; }

    [BsonElement("slug")] public string Slug { get; set; } = "";
    [BsonElement("vendor")] public string Vendor { get; set; } = "";
    [BsonElement("vendorLabel"), BsonIgnoreIfNull] public string? VendorLabel { get; set; }
    [BsonElement("product"), BsonIgnoreIfNull] public string? Product { get; set; }
    [BsonElement("title")] public string Title { get; set; } = "";

    /// <summary>Shown to subscribers. Safe to return from a mobile endpoint.</summary>
    [BsonElement("publicDescription"), BsonIgnoreIfNull] public string? PublicDescription { get; set; }

    /// <summary>
    /// The brief for whoever generates the lesson. Internal: never leaves an administration or
    /// content-generation endpoint. See <see cref="InsightDtos"/> for where that is enforced.
    /// </summary>
    [BsonElement("privateInstructions"), BsonIgnoreIfNull] public string? PrivateInstructions { get; set; }

    /// <summary>What the reviewer asked to be changed. Internal, same as the above.</summary>
    [BsonElement("revisionInstructions"), BsonIgnoreIfNull] public string? RevisionInstructions { get; set; }

    [BsonElement("publishDate"), BsonIgnoreIfNull] public DateTime? PublishDate { get; set; }
    [BsonElement("durationSeconds"), BsonIgnoreIfNull] public int? DurationSeconds { get; set; }

    /// <summary>
    /// Derived from <see cref="DurationSeconds"/> on every write by
    /// <see cref="InsightDuration.Label"/>. Stored rather than computed on read because the mobile
    /// app reads it straight out of the document.
    /// </summary>
    [BsonElement("durationLabel"), BsonIgnoreIfNull] public string? DurationLabel { get; set; }

    [BsonElement("status"), BsonIgnoreIfNull] public string? Status { get; set; }
    [BsonElement("minAppVersion"), BsonIgnoreIfNull] public int? MinAppVersion { get; set; }
    [BsonElement("template"), BsonIgnoreIfNull] public string? Template { get; set; }

    /// <summary>
    /// The animation data, whose shape belongs to the template named in <see cref="Template"/>.
    ///
    /// <para>
    /// Deliberately a <see cref="BsonDocument"/> and not a C# class. connection-flow wants clients,
    /// a proxy, a server and packets; worked-table wants rows and columns; the next template will
    /// want something else again. Typing this would either force every template into one shape or
    /// mean a model change and a deployment for each new one. Validation per template lives in
    /// <see cref="Templates.ITemplateSchema"/>, which is where the knowledge belongs.
    /// </para>
    /// <para>
    /// Numbers survive exactly: timings are read and written as BSON doubles and never routed
    /// through a lossy intermediate.
    /// </para>
    /// </summary>
    [BsonElement("content"), BsonIgnoreIfNull] public BsonDocument? Content { get; set; }

    /// <summary>The teaching paragraphs under the animation.</summary>
    [BsonElement("body"), BsonIgnoreIfNull] public List<string>? Body { get; set; }

    [BsonElement("further"), BsonIgnoreIfNull] public FurtherReading? Further { get; set; }

    /// <summary>
    /// Whether this lesson also has a page on the website, shown in the app as a second link
    /// under the further reading.
    ///
    /// <para>
    /// A flag and not a URL, deliberately. The address is the slug, which already exists and is
    /// already unique, so storing a URL beside it would be a second copy of the same fact and
    /// the two would disagree the first time a slug changed. Absent reads as false, which is
    /// what every lesson written before this was.
    /// </para>
    /// </summary>
    [BsonElement("publishToWeb"), BsonIgnoreIfDefault] public bool PublishToWeb { get; set; }

    /// <summary>
    /// The recording that narrates this lesson, and the anchors tying it to the animation.
    /// Absent means there is none, and the player runs on its own clock as it always did.
    /// </summary>
    [BsonElement("narration"), BsonIgnoreIfNull] public Narration? Narration { get; set; }

    // ---- editorial bookkeeping, all written by the server -------------------------------
    [BsonElement("createdAt"), BsonIgnoreIfNull] public DateTime? CreatedAt { get; set; }
    [BsonElement("updatedAt"), BsonIgnoreIfNull] public DateTime? UpdatedAt { get; set; }
    [BsonElement("generatedAt"), BsonIgnoreIfNull] public DateTime? GeneratedAt { get; set; }
    [BsonElement("reviewedAt"), BsonIgnoreIfNull] public DateTime? ReviewedAt { get; set; }
    [BsonElement("approvedAt"), BsonIgnoreIfNull] public DateTime? ApprovedAt { get; set; }

    /// <summary>
    /// Bumped on every write. A caller sends the version it loaded and the update is refused if it
    /// has moved on, so two administrators cannot silently overwrite one another.
    /// A document without one is treated as version 0.
    /// </summary>
    [BsonElement("version"), BsonIgnoreIfNull] public int? Version { get; set; }

    [BsonElement("generationError"), BsonIgnoreIfNull] public string? GenerationError { get; set; }

    // ---- generation claim, used to make claiming atomic ---------------------------------
    /// <summary>Who holds the claim. Set by the atomic claim, cleared when it ends.</summary>
    [BsonElement("claimedBy"), BsonIgnoreIfNull] public string? ClaimedBy { get; set; }
    [BsonElement("claimedAt"), BsonIgnoreIfNull] public DateTime? ClaimedAt { get; set; }

    /// <summary>
    /// When the claim lapses. A job still Generating past this can be recovered and put back in
    /// the queue; nothing is ever force-released before it.
    /// </summary>
    [BsonElement("claimExpiresAt"), BsonIgnoreIfNull] public DateTime? ClaimExpiresAt { get; set; }

    [BsonIgnore] public LessonStatus State => LessonStatuses.ReadOrDraft(Status);
}

[BsonIgnoreExtraElements]
/// <summary>
/// A lesson's recorded voice, and where it meets the animation.
///
/// <para>
/// Two clocks. The recording runs at the speed a person talks; the animation runs on the timings
/// the content describes, where a 16 second timeout really is 16 seconds. Neither can be
/// stretched to fit the other - speeding the voice up sounds wrong, stretching the animation
/// makes the numbers it teaches a lie - so they are pinned together at named moments and the
/// time between is mapped straight across.
/// </para>
/// </summary>
public sealed class Narration
{
    /// <summary>Where the audio file is. Absolute, because it is not served by this API.</summary>
    [BsonElement("url")] public string Url { get; set; } = "";

    /// <summary>Seconds of recording. Stored because a phone should not have to load the file
    /// to know how long it is.</summary>
    [BsonElement("durationSeconds"), BsonIgnoreIfDefault] public double DurationSeconds { get; set; }

    [BsonElement("anchors")] public List<NarrationAnchor> Anchors { get; set; } = [];
}

/// <summary>One moment in the recording pinned to one moment in the animation.</summary>
public sealed class NarrationAnchor
{
    /// <summary>Seconds into the recording.</summary>
    [BsonElement("audio")] public double Audio { get; set; }

    /// <summary>Seconds into the animation that moment should show.</summary>
    [BsonElement("animation")] public double Animation { get; set; }
}

public sealed class FurtherReading
{
    [BsonElement("label")] public string Label { get; set; } = "";
    [BsonElement("url")] public string Url { get; set; } = "";
}

/// <summary>One place that turns a number of seconds into the words the app shows.</summary>
public static class InsightDuration
{
    /// <summary>
    /// "80 sec", matching the existing documents. Null seconds gives null, so a lesson that has no
    /// duration yet does not gain a misleading label.
    /// </summary>
    public static string? Label(int? seconds) => seconds is > 0 ? $"{seconds} sec" : null;
}
