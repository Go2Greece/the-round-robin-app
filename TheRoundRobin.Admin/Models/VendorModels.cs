using System.ComponentModel.DataAnnotations;

namespace TheRoundRobin.Admin.Models;

/// <summary>A vendor as the administration API returns it.</summary>
public sealed class Vendor
{
    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Name { get; set; } = "";
    public string Label { get; set; } = "";
    public int SortOrder { get; set; }
    public bool Active { get; set; }

    /// <summary>Customer-facing. The app sees this one.</summary>
    public string? PublicDescription { get; set; }

    /// <summary>Internal notes. Reaches this project only; never the app.</summary>
    public string? PrivateDescription { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// The vendor form, shared by Create and Edit. The rules match the API's own, so most mistakes
/// are caught in the browser; the API checks again regardless.
/// </summary>
public sealed class VendorForm
{
    public const string SlugPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    /// <summary>Empty when creating. Read-only on the form when editing.</summary>
    public string? Id { get; set; }

    public DateTime? UpdatedAt { get; set; }

    [Required(ErrorMessage = "Enter a name.")]
    [StringLength(80, ErrorMessage = "A name is at most 80 characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Enter a label.")]
    [StringLength(120, ErrorMessage = "A label is at most 120 characters.")]
    [Display(Name = "Label")]
    public string Label { get; set; } = "";

    [Required(ErrorMessage = "Enter a slug.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "A slug is between 2 and 60 characters.")]
    [RegularExpression(SlugPattern,
        ErrorMessage = "A slug is lower-case letters, digits and single hyphens, for example f5-big-ip.")]
    [Display(Name = "Slug")]
    public string Slug { get; set; } = "";

    [Range(0, 9999, ErrorMessage = "Sort order is between 0 and 9999.")]
    [Display(Name = "Sort order")]
    public int SortOrder { get; set; }

    [Display(Name = "Active")]
    public bool Active { get; set; } = true;

    [StringLength(2000, ErrorMessage = "Keep the public description under 2000 characters.")]
    [Display(Name = "Public description")]
    public string? PublicDescription { get; set; }

    [StringLength(4000, ErrorMessage = "Keep the private description under 4000 characters.")]
    [Display(Name = "Private description")]
    public string? PrivateDescription { get; set; }

    public bool IsNew => string.IsNullOrEmpty(Id);

    public static VendorForm From(Vendor v) => new()
    {
        Id = v.Id, UpdatedAt = v.UpdatedAt, Name = v.Name, Label = v.Label,
        Slug = v.Slug, SortOrder = v.SortOrder, Active = v.Active,
        PublicDescription = v.PublicDescription, PrivateDescription = v.PrivateDescription
    };

    /// <summary>The body the API expects. Only the editable fields travel.</summary>
    public object ToRequest() => new
    {
        slug = Slug.Trim().ToLowerInvariant(),
        name = Name.Trim(),
        label = Label.Trim(),
        sortOrder = SortOrder,
        active = Active,
        publicDescription = PublicDescription,
        privateDescription = PrivateDescription
    };
}
