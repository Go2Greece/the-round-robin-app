using Microsoft.AspNetCore.Mvc;

namespace TheRoundRobin.Api.Controllers;

[ApiController]
[Route("api/vendors")]
public class VendorsController(IContentStore store) : ControllerBase
{
    // GET /api/vendors
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await store.GetVendorsAsync(ct));
}
