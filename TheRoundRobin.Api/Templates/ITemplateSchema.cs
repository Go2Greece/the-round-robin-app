using MongoDB.Bson;

namespace TheRoundRobin.Api.Templates;

/// <summary>One problem found in a piece of animation content.</summary>
/// <param name="Path">Where it is, e.g. "content.packets[3].link".</param>
/// <param name="Message">What is wrong, in a sentence an author can act on.</param>
public readonly record struct TemplateProblem(string Path, string Message)
{
    public override string ToString() => $"{Path}: {Message}";
}

/// <summary>
/// What one animation template expects. Each template owns its own rules, so adding a template
/// means adding an implementation rather than editing a shared model.
///
/// <para>
/// The rules here are derived from the renderer the mobile app actually runs
/// (Resources/Raw/js/templates/*.js), not from a guess, because content that satisfies the
/// renderer is the only definition of valid.
/// </para>
/// </summary>
public interface ITemplateSchema
{
    /// <summary>The value stored in the insight's "template" field, e.g. "connection-flow".</summary>
    string Name { get; }

    /// <summary>A sentence for a template picker.</summary>
    string Summary { get; }

    /// <summary>
    /// A machine-readable description of the shape, handed to whoever is generating content.
    /// JSON Schema with prose notes, so a generator can work from it without seeing the renderer.
    /// </summary>
    BsonDocument Schema { get; }

    /// <summary>Everything wrong with this content, or empty if it will render.</summary>
    IReadOnlyList<TemplateProblem> Validate(BsonDocument? content);
}

/// <summary>Every template the API knows about.</summary>
public sealed class TemplateRegistry(IEnumerable<ITemplateSchema> schemas)
{
    private readonly Dictionary<string, ITemplateSchema> _byName =
        schemas.ToDictionary(s => s.Name, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<ITemplateSchema> All => _byName.Values;

    public ITemplateSchema? Find(string? name) =>
        name is not null && _byName.TryGetValue(name.Trim(), out var s) ? s : null;

    public bool Knows(string? name) => Find(name) is not null;

    /// <summary>
    /// Validates content against the named template. An unknown template is itself the problem,
    /// reported once rather than as a cascade of missing fields.
    /// </summary>
    public IReadOnlyList<TemplateProblem> Validate(string? template, BsonDocument? content)
    {
        var schema = Find(template);
        return schema is null
            ? [new TemplateProblem("template", $"\"{template}\" is not a template this API knows. " +
                $"Known templates: {string.Join(", ", _byName.Keys.Order())}.")]
            : schema.Validate(content);
    }
}
