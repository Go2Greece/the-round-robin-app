using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Api.Admin;
using TheRoundRobin.Api.Auth;

namespace TheRoundRobin.Api.Controllers;

/// <summary>
/// Vendor administration. Behind an API key: reads need either key, writes need the read-write key.
/// The phone never calls these; it uses /api/vendors, which is unchanged and needs no key.
/// </summary>
[ApiController]
[Route("api/admin/vendors")]
[Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ReadPolicy)]
[Produces("application/json")]
public class AdminVendorsController(IVendorAdminStore store) : ControllerBase
{
    // GET /api/admin/vendors
    [HttpGet]
    public async Task<ActionResult<List<VendorResponse>>> List(CancellationToken ct) =>
        Ok(await store.ListAsync(ct));

    // GET /api/admin/vendors/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<VendorResponse>> Get(string id, CancellationToken ct)
    {
        var vendor = await store.GetAsync(id, ct);
        return vendor is null ? Problem("No vendor with that id.", statusCode: 404) : Ok(vendor);
    }

    // POST /api/admin/vendors
    [HttpPost]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<VendorResponse>> Create([FromBody] VendorRequest input, CancellationToken ct)
    {
        var result = await store.CreateAsync(input, ct);
        if (result.Status is not VendorWriteStatus.Ok) return Failed(result);

        return CreatedAtAction(nameof(Get), new { id = result.Vendor!.Id }, result.Vendor);
    }

    // PUT /api/admin/vendors/{id}
    [HttpPut("{id}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<VendorResponse>> Update(string id, [FromBody] VendorRequest input, CancellationToken ct)
    {
        var result = await store.UpdateAsync(id, input, ct);
        return result.Status is VendorWriteStatus.Ok ? Ok(result.Vendor) : Failed(result);
    }

    // DELETE /api/admin/vendors/{id}
    [HttpDelete("{id}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var result = await store.DeleteAsync(id, ct);
        return result.Status is VendorWriteStatus.Ok ? NoContent() : Failed(result);
    }

    /// <summary>Turns a refusal from the store into the right status code and a readable message.</summary>
    private ObjectResult Failed(VendorWriteResult result) => result.Status switch
    {
        VendorWriteStatus.NotFound => Problem(result.Message, statusCode: 404),
        VendorWriteStatus.SlugTaken => Problem(result.Message, statusCode: 409),
        VendorWriteStatus.WouldOrphan => Problem(result.Message, statusCode: 409),
        _ => Problem("The vendor could not be saved.", statusCode: 500)
    };
}
