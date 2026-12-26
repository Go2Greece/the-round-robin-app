using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Api.Admin;
using TheRoundRobin.Api.Auth;

namespace TheRoundRobin.Api.Controllers;

/// <summary>
/// The administration settings. Behind an API key like every other /api/admin route: reads need
/// either key, the save needs the read-write key, and a generation credential is refused.
/// </summary>
[ApiController]
[Route("api/admin/settings")]
[Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ReadPolicy)]
public sealed class AdminSettingsController(ISettingsStore store) : ControllerBase
{
    // GET /api/admin/settings
    [HttpGet]
    public async Task<ActionResult<AdministrationSettings>> Get(CancellationToken ct) =>
        Ok(await store.GetAsync(ct));

    // PUT /api/admin/settings
    [HttpPut]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<AdministrationSettings>> Put(
        [FromBody] AdministrationSettingsRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await store.SaveAsync(request, ct));
    }
}
