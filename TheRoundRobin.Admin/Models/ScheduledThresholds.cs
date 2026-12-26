namespace TheRoundRobin.Admin.Models;

/// <summary>
/// How many scheduled lessons count as comfortable, and how few count as a problem.
///
/// <para>
/// The dashboard's Scheduled lessons tile is coloured from this and nothing else, so the numbers
/// live in one place rather than being spelled out in a view. They are about to become
/// administrator-configurable, at which point this is constructed from the stored settings
/// instead of from <see cref="Default"/>; nothing that reads it has to change.
/// </para>
/// </summary>
/// <param name="Critical">Below this, we are running out of content. Red.</param>
/// <param name="Warning">Below this, stock is getting low. Amber. At or above it, green.</param>
public readonly record struct ScheduledThresholds(int Critical, int Warning)
{
    public static ScheduledThresholds Default => new(10, 50);

    /// <summary>The CSS modifier for a count, and the plain words that go under the number.</summary>
    public (string Tone, string Note) Read(int scheduled) =>
        scheduled < Critical
            ? ("critical", $"Running low: fewer than {Critical} lessons queued")
            : scheduled < Warning
                ? ("warning", $"Getting thin: fewer than {Warning} lessons queued")
                : ("healthy", "A comfortable amount of content queued");
}
