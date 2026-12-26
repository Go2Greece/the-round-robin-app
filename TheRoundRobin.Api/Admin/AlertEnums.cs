namespace TheRoundRobin.Api.Admin;

/// <summary>What an alert is. Stored lower-case ("security", "news"), because the app compares
/// <c>a.category === 'security'</c> on the value it receives.</summary>
public enum AlertType { Security, News }

/// <summary>
/// How serious it is. Stored UPPER-CASE, because the app writes the value straight into a class
/// attribute and its own text: <c>&lt;span class="sev CRITICAL"&gt;CRITICAL&lt;/span&gt;</c>.
/// </summary>
public enum AlertSeverity { Critical, High, Medium, Low, Informational }

/// <summary>Where an alert is in its life. Stored lower-case, matching the existing "published".</summary>
public enum AlertStatus { Draft, Scheduled, Published, Withdrawn }

/// <summary>
/// Turns the enums into the exact strings already in rr_alerts and back again. Nothing else in the
/// code should spell these values, so the stored shape stays in one place.
/// </summary>
public static class AlertValues
{
    public static string Store(AlertType value) => value switch
    {
        AlertType.Security => "security",
        _ => "news"
    };

    public static string Store(AlertSeverity value) => value.ToString().ToUpperInvariant();

    public static string Store(AlertStatus value) => value.ToString().ToLowerInvariant();

    public static AlertType? ReadType(string? stored) => stored?.Trim().ToLowerInvariant() switch
    {
        "security" => AlertType.Security,
        "news" => AlertType.News,
        _ => null
    };

    public static AlertSeverity? ReadSeverity(string? stored) =>
        Enum.TryParse<AlertSeverity>(stored?.Trim(), ignoreCase: true, out var value) ? value : null;

    /// <summary>
    /// A legacy document with no status at all is treated as published, which is how the mobile
    /// endpoints have always behaved. Nothing is ever promoted to published by this read.
    /// </summary>
    public static AlertStatus ReadStatus(string? stored) =>
        Enum.TryParse<AlertStatus>(stored?.Trim(), ignoreCase: true, out var value) ? value : AlertStatus.Published;

    /// <summary>
    /// The app only has styling for CRITICAL, HIGH and MEDIUM. LOW and INFORMATIONAL will render
    /// unstyled until someone adds the two rules to the app's CSS.
    /// </summary>
    public static bool AppHasStyleFor(AlertSeverity severity) =>
        severity is AlertSeverity.Critical or AlertSeverity.High or AlertSeverity.Medium;
}
