using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Api.Admin;
using TheRoundRobin.Api.Auth;

namespace TheRoundRobin.Api.Controllers;

/// <summary>Lessons, for the administration dashboard. Read-only for now.</summary>
[ApiController]
[Route("api/admin/insights")]
[Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ReadPolicy)]
[Produces("application/json")]
public class AdminInsightsController(IInsightAdminStore store) : ControllerBase
{
    // GET /api/admin/insights?vendor=&date=&status=&page=&pageSize=
    // Every filter is optional. With none, every lesson is returned.
    [HttpGet]
    public async Task<ActionResult<InsightPage>> List(
        [FromQuery] string? vendor, [FromQuery] DateOnly? date, [FromQuery] string? status,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        CancellationToken ct = default) =>
        Ok(await store.ListAsync(new InsightQuery
        {
            Vendor = vendor, Date = date, Status = status,
            Page = page, PageSize = pageSize
        }, ct));

    /// <summary>
    /// The statuses the administration panel offers, so the dashboard's dropdown is filled from
    /// the API rather than hard-coded in a view.
    /// </summary>
    // GET /api/admin/insights/statuses
    [HttpGet("statuses")]
    public ActionResult<List<object>> Statuses() =>
        Ok(LessonStatuses.All.Select(s => new
        {
            value = LessonStatuses.Store(s),
            label = System.Text.RegularExpressions.Regex
                .Replace(s.ToString(), "([a-z])([A-Z])", "$1 $2")
        }).ToList());
}
