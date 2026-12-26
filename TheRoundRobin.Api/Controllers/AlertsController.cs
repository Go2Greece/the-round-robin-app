using Microsoft.AspNetCore.Mvc;

namespace TheRoundRobin.Api.Controllers;

[ApiController]
[Route("api/alerts")]
public class AlertsController(IContentStore store) : ControllerBase
{
    // GET /api/alerts?type=security&vendors=f5,cloudflare&limit=50
    //
    // vendors is the list the reader follows, and it decides which alerts they are eligible for:
    // one aimed at all vendors, or one naming a vendor they follow. Omitting it returns every live
    // alert, which is what the app did before and what it still gets until it sends its selection.
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? type, [FromQuery] string? vendors, [FromQuery] int? limit, CancellationToken ct) =>
        Ok(await store.GetAlertListAsync(
            Input.Clean(type), Followed(vendors), Math.Clamp(limit ?? 50, 1, 200), ct));

    private static List<string>? Followed(string? vendors)
    {
        var cleaned = (vendors ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Input.Clean).OfType<string>().Distinct().ToList();
        return cleaned.Count == 0 ? null : cleaned;
    }

    // GET /api/alerts/sample-a1               one alert in full
    [HttpGet("{slug}")]
    public async Task<IActionResult> Get(string slug, CancellationToken ct)
    {
        var s = Input.Clean(slug);
        var doc = s is null ? null : await store.GetAlertAsync(s, ct);
        return doc is null ? NotFound(new { error = "alert not found" }) : Ok(doc);
    }
}
