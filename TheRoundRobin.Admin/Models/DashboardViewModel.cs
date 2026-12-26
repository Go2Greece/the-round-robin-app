namespace TheRoundRobin.Admin.Models;

/// <summary>
/// Everything the dashboard shows. All of it is real data from the API, except the subscriber
/// count, which has nothing behind it yet and is null so the tile can say so.
/// </summary>
public class DashboardViewModel
{
    // ---- the whole picture, not the filtered view ---------------------------------
    public int TotalVendors { get; set; }
    public int TotalLessons { get; set; }
    public int ScheduledLessons { get; set; }
    /// <summary>
    /// Null while subscriber accounts do not exist. The tile says so rather than showing a figure
    /// nothing produces.
    /// </summary>
    public int? ActiveSubscribers { get; set; }
    public List<LessonRow> RecentLessons { get; set; } = [];

    /// <summary>What counts as low. Colours the Scheduled lessons tile and nothing else.</summary>
    public ScheduledThresholds Thresholds { get; set; } = ScheduledThresholds.Default;

    // ---- the filtered schedule, from the API --------------------------------------
    public InsightPage Schedule { get; set; } = new();
    public InsightFilter Filter { get; set; } = new();
    public List<Vendor> Vendors { get; set; } = [];
    public List<StatusOption> Statuses { get; set; } = [];

    /// <summary>Set when the API could not be reached, so the panel can say so.</summary>
    public string? ScheduleError { get; set; }

    /// <summary>Set when the tiles and the recent feed could not be loaded.</summary>
    public string? TilesError { get; set; }
}

/// <summary>One row of the recently added lessons.</summary>
public class LessonRow
{
    public string Title { get; set; } = "";
    public string Vendor { get; set; } = "";
    public int Seconds { get; set; }
    public DateOnly AddedOn { get; set; }
}
