using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TheRoundRobin.Api.Admin;

/// <summary>A product or a role as the administration API returns it.</summary>
public sealed class CatalogueResponse
{
    /// <summary>The MongoDB ObjectId, as a string.</summary>
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("slug")] public string Slug { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("sortOrder")] public int SortOrder { get; set; }
    [JsonPropertyName("active")] public bool Active { get; set; }
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("updatedAt")] public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// How many lessons carry this slug. Always zero until lessons are tagged, which is the step
    /// after this one; it is computed now so the Admin can say why something cannot be deleted
    /// the moment it can be true.
    /// </summary>
    [JsonPropertyName("lessonCount")] public long LessonCount { get; set; }
}

/// <summary>
/// The editable fields of a product or a role. Anything stored on the document and not named here
/// is left alone.
/// </summary>
public sealed class CatalogueRequest
{
    public const string SlugPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    [Required(ErrorMessage = "A slug is required.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "A slug is between 2 and 60 characters.")]
    [RegularExpression(SlugPattern,
        ErrorMessage = "A slug is lower-case letters, digits and single hyphens, for example the-daily-waf.")]
    [JsonPropertyName("slug")]
    public string Slug { get; set; } = "";

    [Required(ErrorMessage = "A name is required.")]
    [StringLength(80, ErrorMessage = "A name is at most 80 characters.")]
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [Range(0, 9999, ErrorMessage = "Sort order is between 0 and 9999.")]
    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; set; }

    [JsonPropertyName("active")]
    public bool Active { get; set; } = true;

    [StringLength(2000, ErrorMessage = "The description cannot be longer than 2000 characters.")]
    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

/// <summary>Why a write could not be done, so the controller can pick the right status code.</summary>
public enum CatalogueWriteStatus
{
    Ok,
    NotFound,
    SlugTaken,
    WouldOrphan
}

public sealed record CatalogueWriteResult(
    CatalogueWriteStatus Status, CatalogueResponse? Item = null, string? Message = null)
{
    public static CatalogueWriteResult Done(CatalogueResponse item) => new(CatalogueWriteStatus.Ok, item);

    public static CatalogueWriteResult Missing(string noun) =>
        new(CatalogueWriteStatus.NotFound, null, $"No {noun} with that id.");

    public static CatalogueWriteResult Taken(string noun, string slug) =>
        new(CatalogueWriteStatus.SlugTaken, null, $"The slug \"{slug}\" is already used by another {noun}.");

    public static CatalogueWriteResult Orphans(string message) =>
        new(CatalogueWriteStatus.WouldOrphan, null, message);
}
