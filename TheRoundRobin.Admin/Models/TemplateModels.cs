namespace TheRoundRobin.Admin.Models;

/// <summary>A template as the list shows it.</summary>
public class TemplateSummary
{
    public string Name { get; set; } = "";
    public string Summary { get; set; } = "";
    public int Version { get; set; }

    /// <summary>published or draft. A draft is not served to the app and nothing validates against it.</summary>
    public string Status { get; set; } = "published";

    public int Rules { get; set; }
    public int RendererBytes { get; set; }
    public int CssBytes { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public bool IsDraft => string.Equals(Status, "draft", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// A template with its code, for reading before publishing it.
///
/// <para>
/// Deliberately not derived from <see cref="TemplateSummary"/>. The list endpoint sends "rules"
/// as a count and this one sends it as the array, so inheriting put two properties on the same
/// JSON name and System.Text.Json refused the type outright - a 500 on the edit page rather
/// than a wrong number. Two shapes with one name is the API's doing; the fix is to stop
/// pretending one model covers both.
/// </para>
/// </summary>
public sealed class TemplateDetail
{
    public string Name { get; set; } = "";
    public string Summary { get; set; } = "";
    public int Version { get; set; }
    public string Status { get; set; } = "published";
    public string Renderer { get; set; } = "";
    public string Css { get; set; } = "";

    /// <summary>The schema exactly as stored. Not typed: a JSON Schema is a document, and
    /// modelling it here would mean this project deciding what a schema may contain.</summary>
    public System.Text.Json.Nodes.JsonNode? Schema { get; set; }

    /// <summary>The rules array as stored, for the same reason.</summary>
    public System.Text.Json.Nodes.JsonNode? Rules { get; set; }

    public bool IsDraft => string.Equals(Status, "draft", StringComparison.OrdinalIgnoreCase);
}

/// <summary>The edit form. The name is shown but never posted: it is the join key.</summary>
public sealed class TemplateEditForm
{
    public string Name { get; set; } = "";
    public string Status { get; set; } = "published";
    public int Version { get; set; }

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(300, MinimumLength = 10)]
    public string Summary { get; set; } = "";

    [System.ComponentModel.DataAnnotations.Required]
    public string Renderer { get; set; } = "";

    public string Css { get; set; } = "";

    /// <summary>JSON Schema, as text, so a syntax error is the author's to see and fix.</summary>
    [System.ComponentModel.DataAnnotations.Required]
    public string SchemaJson { get; set; } = "";

    /// <summary>The rules array, as text, for the same reason.</summary>
    public string RulesJson { get; set; } = "[]";

    public bool IsDraft => string.Equals(Status, "draft", StringComparison.OrdinalIgnoreCase);
}
