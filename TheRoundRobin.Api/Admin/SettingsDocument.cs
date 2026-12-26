using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// rr_settings. One document, found by its <c>key</c> rather than by an id, so there is nothing to
/// look up and nothing to create by hand: the first save upserts it.
/// </summary>
[BsonIgnoreExtraElements]
public sealed class SettingsDocument
{
    public const string AdministrationKey = "administration";

    [BsonId, BsonIgnoreIfDefault] public ObjectId Id { get; set; }

    [BsonElement("key")] public string Key { get; set; } = AdministrationKey;

    [BsonElement("lessonsPageSize")] public int LessonsPageSize { get; set; } = Defaults.LessonsPageSize;

    [BsonElement("scheduledLessonsCriticalThreshold")]
    public int ScheduledLessonsCriticalThreshold { get; set; } = Defaults.Critical;

    [BsonElement("scheduledLessonsWarningThreshold")]
    public int ScheduledLessonsWarningThreshold { get; set; } = Defaults.Warning;

    [BsonElement("updatedAt"), BsonIgnoreIfNull] public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// What the application runs on when rr_settings holds nothing. Named in one place so the API,
    /// the form's Restore Defaults and the dashboard cannot drift apart.
    /// </summary>
    public static class Defaults
    {
        public const int LessonsPageSize = 20;
        public const int Critical = 10;
        public const int Warning = 50;
    }
}
