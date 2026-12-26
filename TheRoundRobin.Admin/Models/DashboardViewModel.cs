namespace TheRoundRobin.Admin.Models;

/// <summary>Everything the dashboard shows. Filled from mock data until the API is wired up.</summary>
public class DashboardViewModel
{
    public int TotalVendors { get; set; }
    public int TotalLessons { get; set; }
    public int ScheduledLessons { get; set; }
    public int ActiveSubscribers { get; set; }

    public List<ScheduledContentRow> UpcomingContent { get; set; } = [];
    public List<LessonRow> RecentLessons { get; set; } = [];
}

/// <summary>One row of the upcoming schedule.</summary>
public class ScheduledContentRow
{
    public DateOnly PublishOn { get; set; }
    public string Vendor { get; set; } = "";
    public string Title { get; set; } = "";

    /// <summary>Ready, Draft or Review. Shown as a word, never as a colour alone.</summary>
    public string Status { get; set; } = "";
}

/// <summary>One row of the recently added lessons.</summary>
public class LessonRow
{
    public string Title { get; set; } = "";
    public string Vendor { get; set; } = "";
    public int Seconds { get; set; }
    public DateOnly AddedOn { get; set; }
}
