using MongoDB.Bson;
using TheRoundRobin.Api.Controllers;
using MongoDB.Driver;

namespace TheRoundRobin.Api.Templates;

/// <summary>What happened when a template was written.</summary>
public enum TemplateWriteStatus { Ok, NameTaken, Invalid }

public sealed record TemplateWriteResult(TemplateWriteStatus Status, string? Problem = null, TemplateDocument? Value = null);

/// <summary>
/// Writes a new template into rr_templates as a draft.
///
/// <para>
/// Draft is not a formality. A template is the JavaScript every phone downloads and runs, so a
/// generator writing one is a different thing from a generator writing lesson content: content is
/// data checked against a schema, a template is code. <see cref="MongoTemplateSource"/> already
/// reads only status "published", so a draft is invisible to validation and to the app until an
/// administrator publishes it. This store can only create drafts; there is deliberately no method
/// here that publishes one, for the same reason the generator cannot publish a lesson.
/// </para>
///
/// <para>
/// Nothing is overwritten. A name already in the collection is refused rather than replaced,
/// because replacing a template changes how every published lesson that uses it draws.
/// </para>
/// </summary>
public sealed class TemplateDraftStore(MongoConnection mongo)
{
    private IMongoCollection<TemplateDocument> Docs =>
        mongo.Database.GetCollection<TemplateDocument>(mongo.Prefix + "templates");

    /// <summary>Every template with its status, for the administrator who decides.</summary>
    public async Task<List<TemplateDocument>> ListAllAsync(CancellationToken ct) =>
        await Docs.Find(Builders<TemplateDocument>.Filter.Empty)
                  .SortBy(d => d.Name).ToListAsync(ct);

    /// <summary>
    /// Publishes a draft, or withdraws a published template back to draft.
    ///
    /// <para>
    /// This is the administrator's half of the split, and the only way a template a generator
    /// wrote becomes code the app will run. Withdrawing is here too, because a template that
    /// turns out to draw something wrong needs taking out of service without being deleted:
    /// deleting it would leave every lesson that names it with nothing to draw.
    /// </para>
    /// </summary>
    public async Task<TemplateWriteResult> SetStatusAsync(string name, string status, CancellationToken ct)
    {
        if (status is not ("published" or "draft"))
            return new TemplateWriteResult(TemplateWriteStatus.Invalid, "A template is either published or draft.");

        var updated = await Docs.FindOneAndUpdateAsync<TemplateDocument>(
            Builders<TemplateDocument>.Filter.Eq(d => d.Name, name),
            Builders<TemplateDocument>.Update
                .Set(d => d.Status, status)
                .Set(d => d.UpdatedAt, DateTime.UtcNow),
            new FindOneAndUpdateOptions<TemplateDocument> { ReturnDocument = ReturnDocument.After },
            ct);

        return updated is null
            ? new TemplateWriteResult(TemplateWriteStatus.Invalid, $"No template called \"{name}\".")
            : new TemplateWriteResult(TemplateWriteStatus.Ok, null, updated);
    }

    /// <summary>
    /// Changes a template that already exists.
    ///
    /// <para>
    /// Editing a published template changes how every published lesson using it draws, which is
    /// why the version is incremented on every save and why the page says so before you press
    /// it. The status is deliberately left alone: forcing an edit back to draft would pull a
    /// working animation out of the app the moment someone fixed a typo in its summary.
    /// </para>
    /// </summary>
    public async Task<TemplateWriteResult> UpdateAsync(string name, NewTemplateRequest request, CancellationToken ct)
    {
        var existing = await Docs.Find(d => d.Name == name).FirstOrDefaultAsync(ct);
        if (existing is null)
            return new TemplateWriteResult(TemplateWriteStatus.Invalid, $"No template called \"{name}\".");

        // The name is the join key between a lesson and its template, so it is not editable here.
        // Renaming one means creating the new name and withdrawing the old, which is a decision
        // rather than an edit.
        var checks = Validate(name, request);
        if (checks is not null) return checks;

        BsonDocument schema;
        try
        {
            schema = BsonDocument.Parse(request.Schema!.ToJsonString());
        }
        catch (Exception e)
        {
            return new TemplateWriteResult(TemplateWriteStatus.Invalid, "The schema is not valid JSON: " + e.Message);
        }

        var updated = await Docs.FindOneAndUpdateAsync<TemplateDocument>(
            Builders<TemplateDocument>.Filter.Eq(d => d.Name, name),
            Builders<TemplateDocument>.Update
                .Set(d => d.Summary, (request.Summary ?? "").Trim())
                .Set(d => d.Renderer, request.Renderer)
                .Set(d => d.Css, request.Css ?? "")
                .Set(d => d.Schema, schema)
                .Set(d => d.Rules, request.Rules ?? [])
                .Set(d => d.UpdatedAt, DateTime.UtcNow)
                .Inc(d => d.Version, 1),
            new FindOneAndUpdateOptions<TemplateDocument> { ReturnDocument = ReturnDocument.After },
            ct);

        return new TemplateWriteResult(TemplateWriteStatus.Ok, null, updated);
    }

    /// <summary>The checks a template must pass whether it is new or edited.</summary>
    private static TemplateWriteResult? Validate(string name, NewTemplateRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Renderer))
            return new TemplateWriteResult(TemplateWriteStatus.Invalid, "A template needs a renderer.");

        // The renderer has to register itself under its own name, or the app will load it and
        // find nothing to call. Cheap to check here, maddening to debug on a phone.
        if (!request.Renderer.Contains($"RR.templates['{name}']") &&
            !request.Renderer.Contains($"RR.templates[\"{name}\"]"))
            return new TemplateWriteResult(TemplateWriteStatus.Invalid,
                $"The renderer must assign to RR.templates['{name}'], or the app cannot draw it.");

        if (request.Schema is null)
            return new TemplateWriteResult(TemplateWriteStatus.Invalid, "A template needs a JSON Schema.");

        return null;
    }

    public async Task<TemplateWriteResult> CreateDraftAsync(NewTemplateRequest request, CancellationToken ct)
    {
        var name = (request.Name ?? "").Trim().ToLowerInvariant();

        // The name is a key: lessons name their template as a string and the $lookup joins on it,
        // so it has to survive a URL and a Mongo field match unchanged.
        if (!System.Text.RegularExpressions.Regex.IsMatch(name, "^[a-z0-9]+(-[a-z0-9]+)*$"))
            return new TemplateWriteResult(TemplateWriteStatus.Invalid,
                "A template name is lower-case letters, digits and single hyphens, e.g. \"monitor-state\".");

        var checks = Validate(name, request);
        if (checks is not null) return checks;

        var existing = await Docs.Find(d => d.Name == name).FirstOrDefaultAsync(ct);
        if (existing is not null)
            return new TemplateWriteResult(TemplateWriteStatus.NameTaken,
                $"A template called \"{name}\" is already in rr_templates. Choose another name; this never overwrites one, because that would change how every published lesson using it draws.");

        BsonDocument schema;
        try
        {
            schema = BsonDocument.Parse(request.Schema.ToJsonString());
        }
        catch (Exception e)
        {
            return new TemplateWriteResult(TemplateWriteStatus.Invalid, "The schema is not valid JSON: " + e.Message);
        }

        var doc = new TemplateDocument
        {
            Name = name,
            Summary = (request.Summary ?? "").Trim(),
            Version = 1,
            Renderer = request.Renderer,
            Css = request.Css ?? "",
            Schema = schema,
            Rules = request.Rules ?? [],
            Status = "draft",
            UpdatedAt = DateTime.UtcNow
        };

        await Docs.InsertOneAsync(doc, cancellationToken: ct);
        return new TemplateWriteResult(TemplateWriteStatus.Ok, null, doc);
    }
}
