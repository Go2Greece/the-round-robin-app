using System.ComponentModel.DataAnnotations;

namespace TheRoundRobin.Admin.Models;

/// <summary>
/// A product or a role as the administration API returns it. One class for both: they are the
/// same shape, and giving each its own would be two of everything to keep in step.
/// </summary>
public sealed class CatalogueItem
{
    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    public bool Active { get; set; }
    public string? Description { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>How many lessons carry this slug. Zero until lessons are tagged.</summary>
    public long LessonCount { get; set; }
}

/// <summary>
/// The form, shared by Create and Edit and by both catalogues. The rules match the API's own, so
/// most mistakes are caught in the browser; the API checks again regardless.
/// </summary>
public sealed class CatalogueForm
{
    public const string SlugPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    /// <summary>Empty when creating. Read-only on the form when editing.</summary>
    public string? Id { get; set; }

    public DateTime? UpdatedAt { get; set; }

    /// <summary>True on the Create page, where there is no id yet.</summary>
    public bool IsNew => string.IsNullOrEmpty(Id);

    [Required(ErrorMessage = "Enter a name.")]
    [StringLength(80, ErrorMessage = "A name is at most 80 characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Enter a slug.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "A slug is between 2 and 60 characters.")]
    [RegularExpression(SlugPattern,
        ErrorMessage = "A slug is lower-case letters, digits and single hyphens, for example the-daily-waf.")]
    [Display(Name = "Slug")]
    public string Slug { get; set; } = "";

    [Range(0, 9999, ErrorMessage = "Sort order is between 0 and 9999.")]
    [Display(Name = "Sort order")]
    public int SortOrder { get; set; }

    [Display(Name = "Active")]
    public bool Active { get; set; } = true;

    [StringLength(2000, ErrorMessage = "The description cannot be longer than 2000 characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    public static CatalogueForm From(CatalogueItem item) => new()
    {
        Id = item.Id,
        UpdatedAt = item.UpdatedAt,
        Name = item.Name,
        Slug = item.Slug,
        SortOrder = item.SortOrder,
        Active = item.Active,
        Description = item.Description
    };

    public object ToRequest() => new
    {
        Slug = Slug.Trim().ToLowerInvariant(),
        Name = Name.Trim(),
        SortOrder,
        Active,
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim()
    };
}
