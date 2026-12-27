using Json.Schema;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TheRoundRobin.Api.Templates;

/// <summary>
/// A template whose rules come from the database rather than from C#.
///
/// <para>
/// The schema that is published to authors is the same schema that validates their content. That
/// is deliberate: the hand-written classes this replaces described the renderer twice, once as
/// JSON Schema for a generator to read and once as C# to check against, and nothing kept the two
/// honest. Here there is one description, and the only way to change it is to change the document.
/// </para>
/// </summary>
public sealed class DatabaseTemplateSchema(TemplateDocument doc) : ITemplateSchema
{
    public string Name => doc.Name;
    public string Summary => doc.Summary;
    public int Version => doc.Version;
    public string Renderer => doc.Renderer;
    public string Css => doc.Css;

    private static readonly JsonWriterSettings Relaxed = new() { OutputMode = JsonOutputMode.RelaxedExtendedJson };

    /// <summary>The stored schema with the rules alongside it, which is what an author is handed.</summary>
    public BsonDocument Schema
    {
        get
        {
            var published = doc.Schema.DeepClone().AsBsonDocument;
            if (doc.Rules.Count > 0)
            {
                published["x-rules"] = new BsonArray(doc.Rules
                    .Select(r => (BsonValue)(r.Message ?? $"{r.kindOrPath()}")));
            }
            return published;
        }
    }

    private JsonSchema? _compiled;
    private JsonSchema? Compiled()
    {
        if (_compiled is not null) return _compiled;
        try { _compiled = JsonSchema.FromText(doc.Schema.ToJson(Relaxed)); }
        catch { _compiled = null; }
        return _compiled;
    }

    public IReadOnlyList<TemplateProblem> Validate(BsonDocument? content)
    {
        if (content is null) return [new TemplateProblem("content", "There is no animation content.")];

        string json;
        JsonNode? node;
        try
        {
            json = content.ToJson(Relaxed);
            node = JsonNode.Parse(json);
        }
        catch (Exception e) { return [new TemplateProblem("content", $"Could not be read as JSON: {e.Message}")]; }

        var problems = new List<TemplateProblem>();

        if (Compiled() is { } schema)
        {
            // The validator wants a JsonElement and the rule engine a JsonNode, so the same text
            // is read as both rather than one being converted into the other.
            using var parsed = JsonDocument.Parse(json);
            var results = schema.Evaluate(parsed.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
            if (!results.IsValid)
            {
                foreach (var d in results.Details)
                {
                    if (d.IsValid || d.Errors is null) continue;
                    var where = "content" + d.InstanceLocation.ToString().Replace("/", ".");
                    foreach (var err in d.Errors)
                        problems.Add(new TemplateProblem(where, err.Value));
                }
                // A schema that failed without naming where is still a failure worth reporting.
                if (problems.Count == 0)
                    problems.Add(new TemplateProblem("content", "Does not match this template's schema."));
            }
        }

        // The rules run whatever the schema said, so an author sees every fault at once rather
        // than fixing one and discovering the next.
        foreach (var rule in doc.Rules)
            problems.AddRange(TemplateRuleEngine.Check(node, rule));

        return problems;
    }
}

internal static class RuleText
{
    public static string kindOrPath(this TemplateRule r) =>
        string.IsNullOrWhiteSpace(r.Path) ? r.Kind : $"{r.Path}: {r.Kind}";
}
