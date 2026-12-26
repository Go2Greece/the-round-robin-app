using MongoDB.Bson;

namespace TheRoundRobin.Api.Alerts;

public interface IUserAlertStore
{
    /// <summary>
    /// Applies one action, creating the document the first time the user touches this alert.
    /// Only the field that action owns is written, so the others keep their values.
    /// </summary>
    Task<UserAlertDocument> ApplyAsync(ObjectId userId, ObjectId alertId, UserAlertAction action, CancellationToken ct);

    Task<Dictionary<ObjectId, UserAlertDocument>> ForUserAsync(ObjectId userId, CancellationToken ct);

    Task EnsureIndexesAsync(CancellationToken ct);
}
