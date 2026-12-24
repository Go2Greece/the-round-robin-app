using Microsoft.AspNetCore.Mvc;

namespace TheRoundRobin.Api.Controllers;

[ApiController]
[Route("api/insights")]
public class InsightsController(IContentStore store) : ControllerBase
{
    // GET /api/insights?vendor=f5&limit=100   headers only, newest first (History)
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? vendor, [FromQuery] int? limit, CancellationToken ct) =>
        Ok(await store.GetInsightListAsync(Input.Clean(vendor), Math.Clamp(limit ?? 100, 1, 500), ct));

    // GET /api/insights/today?vendor=f5       the newest published insight for a vendor, in full
    [HttpGet("today")]
    public async Task<IActionResult> Today([FromQuery] string? vendor, CancellationToken ct)
    {
        var v = Input.Clean(vendor);
        if (v is null) return BadRequest(new { error = "vendor is required, for example /api/insights/today?vendor=f5" });
        var doc = await store.GetTodayInsightAsync(v, DateTime.UtcNow, ct);
        return doc is null ? NotFound(new { error = "no published insight for this vendor" }) : Ok(doc);
    }

    // GET /api/insights/f5-oneconnect         one insight in full
    [HttpGet("{slug}")]
    public async Task<IActionResult> Get(string slug, CancellationToken ct)
    {
        var s = Input.Clean(slug);
        var doc = s is null ? null : await store.GetInsightAsync(s, ct);
        return doc is null ? NotFound(new { error = "insight not found" }) : Ok(doc);
    }
}
