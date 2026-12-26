namespace TheRoundRobin.Admin.Models;

/// <summary>
/// Stand-in figures so the dashboard can be designed before the API is wired up.
/// Nothing here is real. Delete this file once the API supplies the numbers.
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

            UpcomingContent =
            [
                new() { PublishOn = today.AddDays(1), Vendor = "F5",             Title = "SNAT Auto Map and when it runs out of ports", Status = "Ready" },
                new() { PublishOn = today.AddDays(1), Vendor = "Cloudflare",     Title = "Cache rules against page rules",             Status = "Ready" },
                new() { PublishOn = today.AddDays(2), Vendor = "NetScaler",      Title = "Reading an nsconmsg counter trace",          Status = "Review" },
                new() { PublishOn = today.AddDays(3), Vendor = "AWS",            Title = "Target group health checks that lie",        Status = "Draft" },
                new() { PublishOn = today.AddDays(4), Vendor = "Microsoft Azure", Title = "Application Gateway rewrite sets",           Status = "Draft" },
            ],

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
