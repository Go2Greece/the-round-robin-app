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

    public async Task<TemplateWriteResult> CreateDraftAsync(NewTemplateRequest request, CancellationToken ct)
    {
        var name = (request.Name ?? "").Trim().ToLowerInvariant();

        // The name is a key: lessons name their template as a string and the $lookup joins on it,
        // so it has to survive a URL and a Mongo field match unchanged.
        if (!System.Text.RegularExpressions.Regex.IsMatch(name, "^[a-z0-9]+(-[a-z0-9]+)*$"))
            return new TemplateWriteResult(TemplateWriteStatus.Invalid,
                "A template name is lower-case letters, digits and single hyphens, e.g. \"monitor-state\".");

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
