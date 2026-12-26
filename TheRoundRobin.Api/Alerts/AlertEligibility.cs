using TheRoundRobin.Api.Admin;

namespace TheRoundRobin.Api.Alerts;

/// <summary>Which feed an eligible alert belongs in for one subscriber.</summary>
public enum AlertFeed { Active, Archive }

/// <summary>
/// Who may see an alert. Pure functions over an alert and a subscriber's current vendor list, so
/// the same rules serve the mobile feed, the archive and any later notification pass, and can be
/// tested without a database.
/// </summary>
public static class AlertEligibility
{
    /// <summary>
    /// Whether the alert is live right now: published, its publication time reached, and not past
    /// its expiry. Draft, scheduled, withdrawn and expired alerts are all out.
    /// </summary>
    public static bool IsLive(AlertResponse alert, DateTime nowUtc) =>
        alert.Status == AlertStatus.Published
        && alert.PublishedAt is { } published && published <= nowUtc
        && (alert.ExpiresAt is not { } expires || expires > nowUtc);

    /// <summary>
    /// Whether this subscriber's vendor choices reach the alert. A global alert reaches everyone.
    /// A targeted one needs one vendor in common; it is still a single alert however many of the
    /// subscriber's vendors it names, so a multi-vendor alert cannot arrive twice.
    /// </summary>
    public static bool Targets(AlertResponse alert, IEnumerable<string> userVendorSlugs)
    {
        if (alert.AllVendors) return true;
        if (alert.Vendors.Count == 0) return false;

        var mine = new HashSet<string>(userVendorSlugs, StringComparer.OrdinalIgnoreCase);
        return alert.Vendors.Any(mine.Contains);
    }

    /// <summary>
    /// Eligibility is read from the subscriber's vendor list as it is now, never from a stored
    /// audience, so adding a vendor immediately opens up that vendor's existing live alerts.
    /// </summary>
    public static bool IsEligible(AlertResponse alert, IEnumerable<string> userVendorSlugs, DateTime nowUtc) =>
        IsLive(alert, nowUtc) && Targets(alert, userVendorSlugs);

    /// <summary>
    /// The subscriber's alerts, each in its feed, newest first and never duplicated. Archived
    /// alerts leave the active feed but stay reachable in the archive while they remain eligible.
    /// Dismissed alerts are gone from both.
    /// </summary>
    public static List<(AlertResponse Alert, AlertFeed Feed, UserAlertDocument? Interaction)> ForUser(
        IEnumerable<AlertResponse> alerts,
        IEnumerable<string> userVendorSlugs,
        IReadOnlyDictionary<MongoDB.Bson.ObjectId, UserAlertDocument> interactions,
        DateTime nowUtc)
    {
        var mine = userVendorSlugs.ToList();
        var result = new List<(AlertResponse, AlertFeed, UserAlertDocument?)>();

        foreach (var alert in alerts)
        {
            if (!IsEligible(alert, mine, nowUtc)) continue;

            UserAlertDocument? seen = null;
            if (MongoDB.Bson.ObjectId.TryParse(alert.Id, out var oid))
                interactions.TryGetValue(oid, out seen);

            if (seen?.DismissedAt is not null) continue;

            result.Add((alert, seen?.ArchivedAt is null ? AlertFeed.Active : AlertFeed.Archive, seen));
        }

        return result
            .OrderByDescending(x => x.Item1.PublishedAt ?? DateTime.MinValue)
            .ToList();
    }
}
