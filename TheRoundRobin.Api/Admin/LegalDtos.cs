using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TheRoundRobin.Api.Admin;

/// <summary>A legal document as the administration API returns it.</summary>
public sealed class LegalDocumentResponse
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("slug")] public string Slug { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("content")] public string Content { get; set; } = "";
    [JsonPropertyName("version")] public string Version { get; set; } = "";
    [JsonPropertyName("effectiveDate")] public DateTime? EffectiveDate { get; set; }
    [JsonPropertyName("updatedAt")] public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// The editable fields of a legal document. The id and the slug are not among them: both are
/// immutable, because the app looks a document up by slug.
/// </summary>
public sealed class LegalDocumentRequest
{
    [Required(ErrorMessage = "A title is required.")]
    [StringLength(160, ErrorMessage = "A title is at most 160 characters.")]
    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Some content is required.")]
    [StringLength(200_000, ErrorMessage = "The content is too long.")]
    [JsonPropertyName("content")]
    public string Content { get; set; } = "";

    [Required(ErrorMessage = "A version is required.")]
    [StringLength(40, ErrorMessage = "A version is at most 40 characters.")]
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("effectiveDate")]
    public DateTime? EffectiveDate { get; set; }
}
