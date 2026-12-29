using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;
using TheRoundRobin.Admin.Services;

namespace TheRoundRobin.Admin.Controllers;

/// <summary>
/// What goes out, and when, across the vendors a reader can follow.
///
/// <para>
/// The product is one lesson per vendor per working day, so the question this page answers is
/// not "what have we written" - the Lessons list answers that - but "which working day has
/// nothing to send". A gap here is a day a subscriber opens the app and finds yesterday's
/// lesson still sitting there, which is the one failure the whole product cannot survive.
/// </para>
/// </summary>
[Authorize]
[Route("admin/schedule")]
public sealed class ScheduleController(InsightApiClient insights, VendorApiClient vendors, SettingsApiClient settings)
    : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int weeks, [FromQuery] string? from, CancellationToken ct)
    {
        weeks = weeks is < 1 or > 12 ? 4 : weeks;

        // Start on the Monday of the week asked for, so a week is always a whole week and the
        // columns line up however the page is reached.
        var anchor = DateTime.TryParse(from, out var asked) ? asked.Date : DateTime.UtcNow.Date;
        var start = anchor.AddDays(-(((int)anchor.DayOfWeek + 6) % 7));
        var end = start.AddDays(weeks * 7 - 1);

        var vendorResult = await vendors.ListAsync(ct);
        var active = (vendorResult.Value ?? [])
            .Where(v => v.Active)
            .OrderBy(v => v.SortOrder).ThenBy(v => v.Label)
            .Select(v => new VendorOption { Slug = v.Slug, Label = string.IsNullOrWhiteSpace(v.Label) ? v.Name : v.Label })
            .ToList();

        // Every lesson, then filtered here. The API's date filter takes a single day, and this
        // page needs a range; asking for one page of everything is one call instead of twenty.
        var pageSize = (await settings.GetAsync(ct)).Value?.LessonsPageSize ?? 20;
        var listed = await insights.ListAsync(new InsightFilter(), Math.Max(pageSize, 500), ct);

        if (!listed.Ok || listed.Value is null)
        {
            // Not an empty schedule. An empty schedule is a statement about the content, and
            // the content is not what failed.
            return View(new ScheduleView
            {
                Vendors = active, From = start, To = end, Weeks = weeks,
                LoadFailed = listed.Message ?? "The lessons could not be read."
            });
        }

        var all = listed.Value.Items;

        // Only the two statuses that mean something is actually going out. A draft with a date
        // on it is not scheduled, it is a draft, and showing it here would fill a gap that is
        // still a gap.
        var placed = all
            .Where(i => i.PublishDate is not null &&
                        i.Status is LessonStatus.Scheduled or LessonStatus.Published)
            .ToLookup(i => (i.PublishDate!.Value.Date, i.Vendor));

        var today = DateTime.UtcNow.Date;
        var days = new List<ScheduleDay>();

        for (var d = start; d <= end; d = d.AddDays(1))
        {
            // Weekends are left out: the product is one lesson per working day, and six empty
            // Saturdays would read as six failures.
            if (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;

            days.Add(new ScheduleDay
            {
                Date = d,
                IsToday = d == today,
                IsPast = d < today,
                Cells = [.. active.Select(v => new ScheduleCell { Lesson = placed[(d, v.Slug)].FirstOrDefault() })]
            });
        }

        var undated = all
            .Where(i => i.PublishDate is null && i.Status is LessonStatus.Approved or LessonStatus.Scheduled)
            .OrderBy(i => i.VendorLabel).ThenBy(i => i.Title)
            .ToList();

        return View(new ScheduleView
        {
            Vendors = active, Days = days, From = start, To = end, Weeks = weeks, Undated = undated
        });
    }
}
