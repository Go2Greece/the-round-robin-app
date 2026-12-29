using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Api.Admin;
using TheRoundRobin.Api.Auth;

namespace TheRoundRobin.Api.Controllers;

/// <summary>
/// The five routes a catalogue has. Products and roles are the same endpoints over different
/// collections, so they are written once here and bound to a route by the two controllers below.
/// Behind an API key: reads need either key, writes need the read-write key.
/// <para>
/// There is deliberately no mobile equivalent. Which lessons an app is sent is decided on the
/// server, so the phone is never told what the products or the roles are.
/// </para>
/// </summary>
[Produces("application/json")]
public abstract class CatalogueControllerBase(ICatalogueStore store) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CatalogueResponse>>> List(CancellationToken ct) =>
        Ok(await store.ListAsync(ct));

    [HttpGet("{id}")]
    public async Task<ActionResult<CatalogueResponse>> Get(string id, CancellationToken ct)
    {
        var item = await store.GetAsync(id, ct);
        return item is null ? Problem($"No {store.Noun} with that id.", statusCode: 404) : Ok(item);
    }

    [HttpPost]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<CatalogueResponse>> Create(
        [FromBody] CatalogueRequest input, CancellationToken ct)
    {
        var result = await store.CreateAsync(input, ct);
        if (result.Status is not CatalogueWriteStatus.Ok) return Failed(result);

        return CreatedAtAction(nameof(Get), new { id = result.Item!.Id }, result.Item);
    }

    [HttpPut("{id}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<CatalogueResponse>> Update(
        string id, [FromBody] CatalogueRequest input, CancellationToken ct)
    {
        var result = await store.UpdateAsync(id, input, ct);
        return result.Status is CatalogueWriteStatus.Ok ? Ok(result.Item) : Failed(result);
    }

    [HttpDelete("{id}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var result = await store.DeleteAsync(id, ct);
        return result.Status is CatalogueWriteStatus.Ok ? NoContent() : Failed(result);
    }

    /// <summary>Turns a refusal from the store into the right status code and a readable message.</summary>
    private ObjectResult Failed(CatalogueWriteResult result) => result.Status switch
    {
        CatalogueWriteStatus.NotFound => Problem(result.Message, statusCode: 404),
        CatalogueWriteStatus.SlugTaken => Problem(result.Message, statusCode: 409),
        CatalogueWriteStatus.WouldOrphan => Problem(result.Message, statusCode: 409),
        _ => Problem($"The {store.Noun} could not be saved.", statusCode: 500)
    };
}

/// <summary>The products catalogue: The Round Robin, Application Security, The Daily WAF, Study Guides.</summary>
[ApiController]
[Route("api/admin/products")]
[Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ReadPolicy)]
public sealed class AdminProductsController(IProductCatalogueStore store) : CatalogueControllerBase(store);

/// <summary>The professional roles catalogue: engineer, architect, CISO, project manager.</summary>
[ApiController]
[Route("api/admin/roles")]
[Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ReadPolicy)]
public sealed class AdminRolesController(IRoleCatalogueStore store) : CatalogueControllerBase(store);
