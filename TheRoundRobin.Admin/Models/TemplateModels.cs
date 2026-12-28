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

/// <summary>A template with its code, for reading before publishing it.</summary>
public sealed class TemplateDetail : TemplateSummary
{
    public string Renderer { get; set; } = "";
    public string Css { get; set; } = "";
}
