namespace TheRoundRobin.Admin.Models;

/// <summary>
/// What goes out on one working day, for one vendor.
///
/// <para>
/// A day with no lesson is the point of this page, so an empty cell is a first-class thing here
/// rather than the absence of one: the reader needs to see the hole, not fail to notice it.
/// </para>
/// </summary>
public sealed class ScheduleCell
{
    public Insight? Lesson { get; init; }
    public bool IsEmpty => Lesson is null;
}

public sealed class ScheduleDay
{
    public DateTime Date { get; init; }
    public bool IsToday { get; init; }
    public bool IsPast { get; init; }

    /// <summary>One cell per vendor, in the same order as <see cref="ScheduleView.Vendors"/>.</summary>
    public List<ScheduleCell> Cells { get; init; } = [];

    public int Filled => Cells.Count(c => !c.IsEmpty);
    public int Gaps => Cells.Count(c => c.IsEmpty);
}

public sealed class ScheduleView
{
    /// <summary>The vendors across the top: those a reader can follow.</summary>
    public List<VendorOption> Vendors { get; init; } = [];

    public List<ScheduleDay> Days { get; init; } = [];

    public DateTime From { get; init; }
    public DateTime To { get; init; }
    public int Weeks { get; init; } = 4;

    /// <summary>Lessons that are ready but carry no date, so they are going nowhere.</summary>
    public List<Insight> Undated { get; init; } = [];

    /// <summary>Set when the lessons could not be read, so the page never shows an empty
    /// schedule as though that were a fact about the content.</summary>
    public string? LoadFailed { get; init; }

    public int TotalGaps => Days.Where(d => !d.IsPast).Sum(d => d.Gaps);
    public int TotalFilled => Days.Sum(d => d.Filled);
}

public sealed class VendorOption
{
    public string Slug { get; init; } = "";
    public string Label { get; init; } = "";
}
