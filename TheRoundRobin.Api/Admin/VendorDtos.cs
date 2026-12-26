using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TheRoundRobin.Api.Admin;

/// <summary>A vendor as the administration API returns it.</summary>
public sealed class VendorResponse
{
    /// <summary>The MongoDB ObjectId, as a string.</summary>
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("slug")] public string Slug { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("sortOrder")] public int SortOrder { get; set; }
    [JsonPropertyName("active")] public bool Active { get; set; }

    /// <summary>Customer-facing. Also sent to the app.</summary>
    [JsonPropertyName("publicDescription")] public string? PublicDescription { get; set; }

    /// <summary>Internal. This DTO is returned by /api/admin only; the app never sees it.</summary>
    [JsonPropertyName("privateDescription")] public string? PrivateDescription { get; set; }

    [JsonPropertyName("updatedAt")] public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// The editable fields of a vendor, for create and update. Anything stored on the document and not
/// named here is left alone.
/// </summary>
public sealed class VendorRequest
{
    public const string SlugPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    [Required(ErrorMessage = "A slug is required.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "A slug is between 2 and 60 characters.")]
    [RegularExpression(SlugPattern,
        ErrorMessage = "A slug is lower-case letters, digits and single hyphens, for example f5-big-ip.")]
    [JsonPropertyName("slug")]
    public string Slug { get; set; } = "";

    [Required(ErrorMessage = "A name is required.")]
    [StringLength(80, ErrorMessage = "A name is at most 80 characters.")]
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "A label is required.")]
    [StringLength(120, ErrorMessage = "A label is at most 120 characters.")]
    [JsonPropertyName("label")]
    public string Label { get; set; } = "";

    [Range(0, 9999, ErrorMessage = "Sort order is between 0 and 9999.")]
    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; set; }

    [JsonPropertyName("active")]
    public bool Active { get; set; } = true;

    /// <summary>Customer-facing description. Optional.</summary>
    [StringLength(2000, ErrorMessage = "The public description cannot be longer than 2000 characters.")]
    public string? PublicDescription { get; set; }

    /// <summary>Internal notes. Optional, and never sent to the app.</summary>
    [StringLength(4000, ErrorMessage = "The private description cannot be longer than 4000 characters.")]
    public string? PrivateDescription { get; set; }
}

/// <summary>Why a write could not be done, so the controller can pick the right status code.</summary>
public enum VendorWriteStatus
{
    Ok,
    NotFound,
    SlugTaken,
    WouldOrphan
}

public sealed record VendorWriteResult(VendorWriteStatus Status, VendorResponse? Vendor = null, string? Message = null)
{
    public static VendorWriteResult Done(VendorResponse vendor) => new(VendorWriteStatus.Ok, vendor);
    public static VendorWriteResult Missing() => new(VendorWriteStatus.NotFound, null, "No vendor with that id.");
    public static VendorWriteResult Taken(string slug) => new(VendorWriteStatus.SlugTaken, null, $"The slug \"{slug}\" is already used by another vendor.");
    public static VendorWriteResult Orphans(string message) => new(VendorWriteStatus.WouldOrphan, null, message);
}
