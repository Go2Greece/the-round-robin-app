using Microsoft.AspNetCore.Mvc;

namespace TheRoundRobin.Api.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController(IServiceProvider services) : ControllerBase
{
    // GET /api/health
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        try
        {
            await services.GetRequiredService<IContentStore>().PingAsync(ct);
            return Ok(new { status = "ok", database = "connected" });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { status = "error", database = "not connected", reason = ex.Message });
        }
    }
}
