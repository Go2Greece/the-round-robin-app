using MongoDB.Driver;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// rr_settings, one document. Reading when nothing is stored returns the defaults rather than
/// nothing, so every caller has usable values from the first run; <c>Stored</c> says which it got.
/// </summary>
public sealed class MongoSettingsStore(MongoConnection mongo) : ISettingsStore
{
    private IMongoCollection<SettingsDocument> Docs => mongo.Collection<SettingsDocument>("settings");

    private static FilterDefinition<SettingsDocument> Administration =>
        Builders<SettingsDocument>.Filter.Eq(d => d.Key, SettingsDocument.AdministrationKey);

    public async Task<AdministrationSettings> GetAsync(CancellationToken ct)
    {
        var doc = await Docs.Find(Administration).FirstOrDefaultAsync(ct);
        return doc is null
            ? new AdministrationSettings(
                SettingsDocument.Defaults.LessonsPageSize,
                SettingsDocument.Defaults.Critical,
                SettingsDocument.Defaults.Warning,
                null, Stored: false)
            : new AdministrationSettings(
                doc.LessonsPageSize,
                doc.ScheduledLessonsCriticalThreshold,
                doc.ScheduledLessonsWarningThreshold,
                doc.UpdatedAt, Stored: true);
    }

    public async Task<AdministrationSettings> SaveAsync(AdministrationSettingsRequest input, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        // An upsert on the key, so the document is created by the first save and there is never a
        // second one. SetOnInsert writes the key only when creating, so a save never rewrites it.
        var update = Builders<SettingsDocument>.Update
            .SetOnInsert(d => d.Key, SettingsDocument.AdministrationKey)
            .Set(d => d.LessonsPageSize, input.LessonsPageSize)
            .Set(d => d.ScheduledLessonsCriticalThreshold, input.ScheduledLessonsCriticalThreshold)
            .Set(d => d.ScheduledLessonsWarningThreshold, input.ScheduledLessonsWarningThreshold)
            .Set(d => d.UpdatedAt, now);

        await Docs.UpdateOneAsync(Administration, update, new UpdateOptions { IsUpsert = true }, ct);

        return new AdministrationSettings(
            input.LessonsPageSize,
            input.ScheduledLessonsCriticalThreshold,
            input.ScheduledLessonsWarningThreshold,
            now, Stored: true);
    }
}
