namespace TheRoundRobin.Api;

/// <summary>
/// Read-only access to The Round Robin content. Every method returns plain values
/// (dictionaries, lists, strings, numbers, dates) that serialise straight to JSON.
/// </summary>
public interface IContentStore
{
    Task<bool> PingAsync(CancellationToken ct);
    Task<List<Dictionary<string, object?>>> GetVendorsAsync(CancellationToken ct);
    /// <summary>Published insights, newest first, without the diagram content or body text.</summary>
    Task<List<Dictionary<string, object?>>> GetInsightListAsync(string? vendor, int limit, CancellationToken ct);
    /// <summary>The newest published insight for a vendor dated today or earlier, in full.</summary>
    Task<Dictionary<string, object?>?> GetTodayInsightAsync(string vendor, DateTime nowUtc, CancellationToken ct);
    Task<Dictionary<string, object?>?> GetInsightAsync(string slug, CancellationToken ct);
    /// <summary>Published alerts, newest first, without the detail section.</summary>
    Task<List<Dictionary<string, object?>>> GetAlertListAsync(
        string? type, IReadOnlyList<string>? followed, int limit, CancellationToken ct);
    Task<Dictionary<string, object?>?> GetAlertAsync(string slug, CancellationToken ct);
}
