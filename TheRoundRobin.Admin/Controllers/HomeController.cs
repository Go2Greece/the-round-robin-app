using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

public class HomeController(
    InsightApiClient insights, VendorApiClient vendors) : Controller
{
    /// <summary>
    /// The dashboard. The four global counters and the recent-lessons feed are still mock; the
    /// scheduled-content panel reads real, filtered data from the API.
    /// </summary>
    // GET / ?vendor=&date=&status=
    public async Task<IActionResult> Index([FromQuery] ScheduleFilter filter, CancellationToken ct)
    {
        var model = MockDashboard.Build();
        model.Filter = filter;

        var schedule = await insights.ScheduleAsync(filter, pageSize: 25, ct);
        if (schedule.Ok && schedule.Value is not null) model.Schedule = schedule.Value;
        else model.ScheduleError = schedule.Message;

        var catalogue = await vendors.ListAsync(ct);
        model.Vendors = (catalogue.Value ?? []).OrderBy(v => v.SortOrder).ThenBy(v => v.Name).ToList();

        var statuses = await insights.StatusesAsync(ct);
        model.Statuses = statuses.Value ?? [];

        return View(model);
    }
}
