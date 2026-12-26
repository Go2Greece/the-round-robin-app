using System.ComponentModel.DataAnnotations;

namespace TheRoundRobin.Admin.Models;

/// <summary>A legal document as the administration API returns it.</summary>
public sealed class LegalDocument
{
    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string Version { get; set; } = "";
    public DateTime? EffectiveDate { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// The legal document editor. The slug and the id are shown but cannot be changed, and there is no
/// create or delete: documents are added by hand in Atlas.
/// </summary>
public sealed class LegalDocumentForm
{
    public string Id { get; set; } = "";

    /// <summary>Read-only on the form.</summary>
    public string Slug { get; set; } = "";

    public DateTime? UpdatedAt { get; set; }

    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(160, ErrorMessage = "A title is at most 160 characters.")]
    [Display(Name = "Document title")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Enter a version.")]
    [StringLength(40, ErrorMessage = "A version is at most 40 characters.")]
    [Display(Name = "Version")]
    public string Version { get; set; } = "";

    [DataType(DataType.Date)]
    [Display(Name = "Effective date")]
    public DateTime? EffectiveDate { get; set; }

    [Required(ErrorMessage = "The document cannot be empty.")]
    [StringLength(200_000, ErrorMessage = "The content is too long.")]
    [Display(Name = "Document content")]
    public string Content { get; set; } = "";

    public static LegalDocumentForm From(LegalDocument d) => new()
    {
        Id = d.Id, Slug = d.Slug, Title = d.Title, Version = d.Version,
        EffectiveDate = d.EffectiveDate, Content = d.Content, UpdatedAt = d.UpdatedAt
    };

    /// <summary>The body the API expects. The slug does not travel: it cannot change.</summary>
    public object ToRequest() => new
    {
        title = Title.Trim(),
        version = Version.Trim(),
        effectiveDate = EffectiveDate?.ToUniversalTime(),
        content = Content.Replace("\r\n", "\n").Trim()
    };
}
