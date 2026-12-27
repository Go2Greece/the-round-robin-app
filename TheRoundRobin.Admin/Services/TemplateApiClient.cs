using System.Text.Json.Serialization;

namespace TheRoundRobin.Admin.Services;

/// <summary>One animation template as the API hands it over: the renderer and the styling it needs.</summary>
public sealed class TemplateView
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("version")] public int Version { get; set; }
    [JsonPropertyName("summary")] public string Summary { get; set; } = "";
    [JsonPropertyName("renderer")] public string Renderer { get; set; } = "";
    [JsonPropertyName("css")] public string Css { get; set; } = "";
}

/// <summary>The animation templates, over the API. Read only; authoring them comes later.</summary>
public sealed class TemplateApiClient(AdminApiClient api)
{
    public Task<ApiResult<List<TemplateView>>> ListAsync(CancellationToken ct) =>
        api.GetAsync<List<TemplateView>>("api/templates", ct);
}
