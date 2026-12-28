using System.ComponentModel.DataAnnotations;

namespace TheRoundRobin.Api.Controllers;

internal static class Input
{
    /// <summary>Slugs, vendor ids and alert types are short lower-case words with hyphens. Anything else is treated as absent.</summary>
    public static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        value = value.Trim().ToLowerInvariant();
        return value.Length <= 80 && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_') ? value : null;
    }
}

/// <summary>
/// A new animation template, written by a generator. It lands as a draft: nothing here sets a
/// status, and the store refuses to overwrite a name that already exists.
/// </summary>
public sealed class NewTemplateRequest
{
    /// <summary>Lower-case letters, digits and single hyphens, e.g. "monitor-state".</summary>
    [Required] public string Name { get; set; } = "";

    /// <summary>One line, shown in the template picker.</summary>
    [Required, StringLength(300, MinimumLength = 10)] public string Summary { get; set; } = "";

    /// <summary>The JavaScript that draws it. Must assign to RR.templates['name'].</summary>
    [Required] public string Renderer { get; set; } = "";

    /// <summary>The styles it needs. Prefix every selector so it cannot touch the app's shell.</summary>
    public string Css { get; set; } = "";

    /// <summary>JSON Schema for the content an author supplies.</summary>
    [Required] public System.Text.Json.Nodes.JsonNode? Schema { get; set; }

    /// <summary>What a schema cannot express, in the engine's eight-kind vocabulary.</summary>
    public List<TheRoundRobin.Api.Templates.TemplateRule> Rules { get; set; } = [];
}
