namespace TheRoundRobin.Admin.Models;

/// <summary>
/// Everything the dashboard shows. The four global counters and the recent-lessons feed are still
/// mock; the scheduled-content panel and its counters are real, filtered data from the API.
/// </summary>
public class DashboardViewModel
{
    // ---- global, still mock -------------------------------------------------------
    public int TotalVendors { get; set; }
    public int TotalLessons { get; set; }
    public int ScheduledLessons { get; set; }
    public int ActiveSubscribers { get; set; }
    public List<LessonRow> RecentLessons { get; set; } = [];

    // ---- the filtered schedule, from the API --------------------------------------
    public InsightPage Schedule { get; set; } = new();
    public ScheduleFilter Filter { get; set; } = new();
    public List<Vendor> Vendors { get; set; } = [];
    public List<LessonStatusOption> Statuses { get; set; } = [];

    /// <summary>Set when the API could not be reached, so the panel can say so.</summary>
    public string? ScheduleError { get; set; }
}

/// <summary>One row of the recently added lessons.</summary>
public class LessonRow
{
    public string Title { get; set; } = "";
    public string Vendor { get; set; } = "";
    public int Seconds { get; set; }
    public DateOnly AddedOn { get; set; }
}
