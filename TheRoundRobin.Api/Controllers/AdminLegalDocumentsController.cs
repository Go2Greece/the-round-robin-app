using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Api.Admin;
using TheRoundRobin.Api.Auth;

namespace TheRoundRobin.Api.Controllers;

/// <summary>
/// Legal document administration: read and update only. There is deliberately no POST, PATCH or
/// DELETE. Documents are created by hand in Atlas.
/// </summary>
[ApiController]
[Route("api/admin/legal-documents")]
[Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.ReadPolicy)]
[Produces("application/json")]
public class AdminLegalDocumentsController(ILegalDocumentStore store) : ControllerBase
{
    // GET /api/admin/legal-documents
    [HttpGet]
    public async Task<ActionResult<List<LegalDocumentResponse>>> List(CancellationToken ct) =>
        Ok(await store.ListAsync(ct));

    // GET /api/admin/legal-documents/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<LegalDocumentResponse>> Get(string id, CancellationToken ct)
    {
        var doc = await store.GetAsync(id, ct);
        return doc is null ? Problem("No legal document with that id.", statusCode: 404) : Ok(doc);
    }

    // PUT /api/admin/legal-documents/{id}
    [HttpPut("{id}")]
    [Authorize(AuthenticationSchemes = ApiKeyDefaults.Scheme, Policy = ApiKeyDefaults.WritePolicy)]
    public async Task<ActionResult<LegalDocumentResponse>> Update(
        string id, [FromBody] LegalDocumentRequest input, CancellationToken ct)
    {
        var saved = await store.UpdateAsync(id, input, ct);
        return saved is null ? Problem("No legal document with that id.", statusCode: 404) : Ok(saved);
    }
}
