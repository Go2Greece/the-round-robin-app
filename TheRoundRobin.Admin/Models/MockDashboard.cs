namespace TheRoundRobin.Admin.Models;

/// <summary>
/// Stand-in figures for the parts of the dashboard the API does not supply yet: the four global
/// counters and the recent-lessons feed. The scheduled-content panel is real data and no longer
/// comes from here. Delete this file once the API supplies the rest.
/// </summary>
public static class MockDashboard
{
    public static DashboardViewModel Build()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return new DashboardViewModel
        {
            TotalVendors = 6,
            TotalLessons = 148,
            ScheduledLessons = 32,
            ActiveSubscribers = 1284,

            RecentLessons =
            [
                new() { Title = "Understanding OneConnect",        Vendor = "F5",         Seconds = 90, AddedOn = today.AddDays(-1) },
                new() { Title = "Virtual server precedence",       Vendor = "F5",         Seconds = 85, AddedOn = today.AddDays(-2) },
                new() { Title = "Least Connections in practice",   Vendor = "F5",         Seconds = 75, AddedOn = today.AddDays(-4) },
                new() { Title = "Argo Smart Routing, plainly",     Vendor = "Cloudflare", Seconds = 80, AddedOn = today.AddDays(-5) },
                new() { Title = "Persistence on NetScaler",        Vendor = "NetScaler",  Seconds = 90, AddedOn = today.AddDays(-6) },
            ],
        };
    }
}
