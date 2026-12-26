using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

public class HomeController(
    InsightApiClient insights, VendorApiClient vendors, SettingsApiClient settings) : Controller
{
    /// <summary>
    /// The dashboard. Everything on it is real except the subscriber count, which has nothing
    /// behind it yet and says so.
    /// </summary>
    // GET / ?vendor=&date=&status=
    public async Task<IActionResult> Index([FromQuery] InsightFilter filter, CancellationToken ct)
    {
        var model = new DashboardViewModel { Filter = filter };

        var schedule = await insights.ScheduleAsync(filter, pageSize: 25, ct);
        if (schedule.Ok && schedule.Value is not null) model.Schedule = schedule.Value;
        else model.ScheduleError = schedule.Message;

        var catalogue = await vendors.ListAsync(ct);
        model.Vendors = (catalogue.Value ?? []).OrderBy(v => v.SortOrder).ThenBy(v => v.Name).ToList();

        var statuses = await insights.StatusesAsync(ct);
        model.Statuses = statuses.Value ?? [];

        // What counts as running low, as configured in Settings. Read per request, so a change
        // colours the tile on the next load. The built-in defaults stand in if it cannot be read.
        var configured = await settings.GetAsync(ct);
        model.Thresholds = (configured.Value ?? new AdministrationSettings()).Thresholds;

        model.TotalVendors = model.Vendors.Count(v => v.Active);

        // The tiles describe everything, not the filtered view, so they ask without a filter.
        // Sorted newest first, which also gives the recently-added feed in the same call.
        var everything = await insights.ListAsync(
            new InsightFilter { Sort = "createdAt", Descending = true }, pageSize: 5, ct);

        if (everything.Ok && everything.Value is not null)
        {
            var all = everything.Value.Summary;
            model.TotalLessons = (int)all.Of(LessonStatus.Published);
            model.ScheduledLessons = (int)all.Of(LessonStatus.Scheduled);

            model.RecentLessons = [.. everything.Value.Items.Select(i => new LessonRow
            {
                Title = i.Title,
                Vendor = i.VendorName,
                Seconds = i.DurationSeconds ?? 0,
                AddedOn = DateOnly.FromDateTime((i.UpdatedAt ?? DateTime.UtcNow).ToLocalTime())
            })];
        }
        else
        {
            model.TilesError = everything.Message;
        }

        // Subscriber accounts are not built, so there is no figure to show. See CLAUDE.md.
        model.ActiveSubscribers = null;

        return View(model);
    }
}
