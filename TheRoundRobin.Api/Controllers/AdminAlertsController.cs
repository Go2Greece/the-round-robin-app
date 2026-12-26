using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Api.Admin;
using TheRoundRobin.Api.Auth;

namespace TheRoundRobin.Api.Controllers;

/// <summary>Alerts and news for the administration panel.</summary>
[ApiController]
[Route("api/admin/alerts")]
[Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ReadPolicy)]
[Produces("application/json")]
public class AdminAlertsController(IAlertAdminStore store) : ControllerBase
{
    // GET /api/admin/alerts?search=&vendor=&type=&severity=&status=&page=&pageSize=
    [HttpGet]
    public async Task<ActionResult<AlertPage>> List(
        [FromQuery] string? search, [FromQuery] string? vendor,
        [FromQuery] AlertType? type, [FromQuery] AlertSeverity? severity, [FromQuery] AlertStatus? status,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        CancellationToken ct = default) =>
        Ok(await store.ListAsync(new AlertQuery
        {
            Search = search, Vendor = vendor, Type = type, Severity = severity,
            Status = status, Page = page, PageSize = pageSize
        }, ct));

    // GET /api/admin/alerts/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<AlertResponse>> Get(string id, CancellationToken ct)
    {
        var alert = await store.GetAsync(id, ct);
        return alert is null ? Problem("No alert with that id.", statusCode: 404) : Ok(alert);
    }

    // POST /api/admin/alerts
    [HttpPost]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<AlertResponse>> Create([FromBody] AlertRequest input, CancellationToken ct)
    {
        var result = await store.CreateAsync(input, ct);
        return result.Status == AlertWriteStatus.Ok
            ? CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value)
            : Failed(result);
    }

    // PUT /api/admin/alerts/{id}
    [HttpPut("{id}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<AlertResponse>> Update(
        string id, [FromBody] AlertRequest input, CancellationToken ct)
    {
        var result = await store.UpdateAsync(id, input, ct);
        return result.Status == AlertWriteStatus.Ok ? Ok(result.Value) : Failed(result);
    }

    // DELETE /api/admin/alerts/{id} — drafts only; anything published is withdrawn instead.
    [HttpDelete("{id}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var result = await store.DeleteAsync(id, ct);
        return result.Status == AlertWriteStatus.Ok ? NoContent() : Failed(result);
    }

    private ObjectResult Failed(AlertWriteResult result) => result.Status switch
    {
        AlertWriteStatus.NotFound => Problem(result.Message, statusCode: 404),
        AlertWriteStatus.UnknownVendor => Problem(result.Message, statusCode: 422),
        AlertWriteStatus.DeleteNeedsDraft => Problem(result.Message, statusCode: 409),
        _ => Problem("The alert could not be saved.", statusCode: 500)
    };
}
