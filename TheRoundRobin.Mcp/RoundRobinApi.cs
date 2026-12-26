using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TheRoundRobin.Mcp;

/// <summary>
/// How this server reaches The Round Robin.
/// <para>
/// Configuration, in order of precedence: environment variables RoundRobin__ApiBase and
/// RoundRobin__ContentKey, then user secrets for a local run. The key is never written to the
/// repository and never logged.
/// </para>
/// </summary>
public sealed class RoundRobinOptions
{
    public string ApiBase { get; set; } = "http://127.0.0.1:5080";

    /// <summary>
    /// The ContentGeneration key. It opens /api/content only, so even if it leaked it could not
    /// approve, publish or delete anything.
    /// </summary>
    public string ContentKey { get; set; } = "";
}

/// <summary>
/// The only way this server talks to The Round Robin: over HTTP, to the content-generation
/// endpoints. It never opens a MongoDB connection, so every rule the API enforces — the state
/// machine, the atomic claim, template validation — applies here too and cannot be sidestepped.
/// </summary>
public sealed class RoundRobinApi(HttpClient http, RoundRobinOptions options)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    /// <summary>Thrown when the API refuses, carrying its own words so the model can act on them.</summary>
    public sealed class ApiException(string message) : Exception(message);

    public async Task<JsonNode?> GetAsync(string path, CancellationToken ct) =>
        await SendAsync(new HttpRequestMessage(HttpMethod.Get, path), ct);

    public async Task<JsonNode?> PostAsync(string path, object? body, CancellationToken ct)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: Json);
        return await SendAsync(request, ct);
    }

    private async Task<JsonNode?> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(options.ContentKey))
            throw new ApiException(
                "No content-generation key is configured. Set RoundRobin__ContentKey in the MCP " +
                "server's environment to the value of ApiKeys:ContentGeneration on the API.");

        request.Headers.Add("X-API-Key", options.ContentKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException e)
        {
            throw new ApiException(
                $"Could not reach The Round Robin API at {options.ApiBase}. Is it running? ({e.Message})");
        }

        var text = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            throw new ApiException(Explain(response.StatusCode, text));

        return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
    }

    /// <summary>Turns an HTTP failure into something a model can read and act on.</summary>
    private static string Explain(System.Net.HttpStatusCode code, string body)
    {
        var detail = Detail(body);

        return code switch
        {
            System.Net.HttpStatusCode.Unauthorized =>
                "The API rejected the content-generation key. Check RoundRobin__ContentKey matches " +
                "ApiKeys:ContentGeneration on the API.",
            System.Net.HttpStatusCode.Forbidden =>
                "That key is not a content-generation key. Administration keys cannot use this server.",
            System.Net.HttpStatusCode.NotFound =>
                $"Not found. {detail}",
            System.Net.HttpStatusCode.Conflict =>
                $"Refused: {detail}",
            System.Net.HttpStatusCode.UnprocessableEntity =>
                $"Refused: {detail}",
            _ => $"The API answered {(int)code}. {detail}"
        };
    }

    /// <summary>Pulls the message out of a ProblemDetails or a validation problem.</summary>
    private static string Detail(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "";
        try
        {
            var node = JsonNode.Parse(body);
            if (node?["detail"] is { } d) return d.ToString();

            if (node?["errors"] is JsonObject errors)
            {
                var lines = new StringBuilder();
                foreach (var (field, values) in errors)
                {
                    if (values is not JsonArray list) continue;
                    foreach (var v in list) lines.AppendLine($"  - {v}");
                }
                return "the submission was not accepted:\n" + lines.ToString().TrimEnd();
            }

            if (node?["title"] is { } t) return t.ToString();
        }
        catch (JsonException) { /* not JSON; fall through to the raw body */ }

        return body.Length > 500 ? body[..500] + "..." : body;
    }

    /// <summary>Pretty JSON, which is what an MCP tool hands back.</summary>
    public static string Render(JsonNode? node) =>
        node is null ? "(no content)" : node.ToJsonString(Json);
}
