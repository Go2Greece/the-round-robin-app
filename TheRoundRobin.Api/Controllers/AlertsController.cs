using Microsoft.AspNetCore.Mvc;

namespace TheRoundRobin.Api.Controllers;

[ApiController]
[Route("api/alerts")]
public class AlertsController(IContentStore store) : ControllerBase
{
    // GET /api/alerts?type=security&limit=50  newest first, without the detail section
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? type, [FromQuery] int? limit, CancellationToken ct) =>
        Ok(await store.GetAlertListAsync(Input.Clean(type), Math.Clamp(limit ?? 50, 1, 200), ct));

    // GET /api/alerts/sample-a1               one alert in full
    [HttpGet("{slug}")]
    public async Task<IActionResult> Get(string slug, CancellationToken ct)
    {
        var s = Input.Clean(slug);
        var doc = s is null ? null : await store.GetAlertAsync(s, ct);
        return doc is null ? NotFound(new { error = "alert not found" }) : Ok(doc);
    }
}
