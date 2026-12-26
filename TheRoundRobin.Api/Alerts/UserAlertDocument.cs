using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TheRoundRobin.Api.Alerts;

/// <summary>
/// One subscriber's dealings with one alert, in rr_user_alerts. A document exists only once the
/// user has actually done something: nothing is written when an alert is published, so an alert
/// with no document here is simply unread.
///
/// Every state is its own nullable timestamp rather than a flag or a single "state" field, so
/// marking an alert read cannot disturb whether it is saved, liked or archived.
/// </summary>
[BsonIgnoreExtraElements]
public sealed class UserAlertDocument
{
    [BsonId] public ObjectId Id { get; set; }

    [BsonElement("userId")] public ObjectId UserId { get; set; }
    [BsonElement("alertId")] public ObjectId AlertId { get; set; }

    [BsonElement("readAt")] [BsonIgnoreIfNull] public DateTime? ReadAt { get; set; }
    [BsonElement("archivedAt")] [BsonIgnoreIfNull] public DateTime? ArchivedAt { get; set; }
    [BsonElement("savedAt")] [BsonIgnoreIfNull] public DateTime? SavedAt { get; set; }
    [BsonElement("likedAt")] [BsonIgnoreIfNull] public DateTime? LikedAt { get; set; }
    [BsonElement("dismissedAt")] [BsonIgnoreIfNull] public DateTime? DismissedAt { get; set; }

    [BsonElement("updatedAt")] public DateTime UpdatedAt { get; set; }
}

/// <summary>The nine things a subscriber can do to an alert.</summary>
public enum UserAlertAction
{
    MarkRead, MarkUnread,
    Archive, Restore,
    Save, Unsave,
    Like, Unlike,
    Dismiss
}
