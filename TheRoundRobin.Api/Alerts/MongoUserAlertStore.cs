using MongoDB.Bson;
using MongoDB.Driver;

namespace TheRoundRobin.Api.Alerts;

/// <summary>rr_user_alerts. One document per user and alert, created on first interaction.</summary>
public sealed class MongoUserAlertStore(MongoConnection mongo, ILogger<MongoUserAlertStore> log) : IUserAlertStore
{
    private IMongoCollection<UserAlertDocument> Interactions =>
        mongo.Collection<UserAlertDocument>("user_alerts");

    private static readonly FilterDefinitionBuilder<UserAlertDocument> F =
        Builders<UserAlertDocument>.Filter;

    public async Task EnsureIndexesAsync(CancellationToken ct)
    {
        try
        {
            await Interactions.Indexes.CreateOneAsync(
                new CreateIndexModel<UserAlertDocument>(
                    Builders<UserAlertDocument>.IndexKeys.Ascending(x => x.UserId).Ascending(x => x.AlertId),
                    new CreateIndexOptions { Unique = true, Name = "rr_user_alerts_user_alert_unique" }),
                cancellationToken: ct);
        }
        catch (MongoCommandException e)
        {
            log.LogWarning("rr_user_alerts index was not created: {Reason}", e.Message);
        }
    }

    public async Task<UserAlertDocument> ApplyAsync(
        ObjectId userId, ObjectId alertId, UserAlertAction action, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var set = Builders<UserAlertDocument>.Update.Set(x => x.UpdatedAt, now);

        // Each action touches exactly one timestamp. Nothing else is written, so the other states
        // survive untouched: marking an alert read never clears that it was saved or liked.
        set = action switch
        {
            UserAlertAction.MarkRead => set.Set(x => x.ReadAt, now),
            UserAlertAction.MarkUnread => set.Set(x => x.ReadAt, null),
            UserAlertAction.Archive => set.Set(x => x.ArchivedAt, now),
            UserAlertAction.Restore => set.Set(x => x.ArchivedAt, null),
            UserAlertAction.Save => set.Set(x => x.SavedAt, now),
            UserAlertAction.Unsave => set.Set(x => x.SavedAt, null),
            UserAlertAction.Like => set.Set(x => x.LikedAt, now),
            UserAlertAction.Unlike => set.Set(x => x.LikedAt, null),
            UserAlertAction.Dismiss => set.Set(x => x.DismissedAt, now),
            _ => set
        };

        // The upsert here is the whole point of the collection: the first interaction creates the
        // record. SetOnInsert keeps the identity fields off the update path.
        var update = set
            .SetOnInsert(x => x.UserId, userId)
            .SetOnInsert(x => x.AlertId, alertId);

        return await Interactions.FindOneAndUpdateAsync(
            F.Eq(x => x.UserId, userId) & F.Eq(x => x.AlertId, alertId),
            update,
            new FindOneAndUpdateOptions<UserAlertDocument>
            { IsUpsert = true, ReturnDocument = ReturnDocument.After },
            ct);
    }

    public async Task<Dictionary<ObjectId, UserAlertDocument>> ForUserAsync(ObjectId userId, CancellationToken ct)
    {
        var docs = await Interactions.Find(F.Eq(x => x.UserId, userId)).ToListAsync(ct);
        return docs.ToDictionary(x => x.AlertId);
    }
}
