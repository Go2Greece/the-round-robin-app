using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace TheRoundRobin.Admin.Services;

/// <summary>
/// Calls the administration API over HTTP, from the server. Reads go out with the read-only key,
/// writes with the read-write key, by using the two named clients. Every module uses this.
/// </summary>
public sealed class AdminApiClient(IHttpClientFactory factory, ILogger<AdminApiClient> log)
{
    // The API sends enums by name ("Security", "Critical"), so the converter is needed in both
    // directions: without it a value like "Security" fails to parse and the whole response is lost.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken ct) =>
        SendAsync<T>(AdminApiOptions.ReadClient, new HttpRequestMessage(HttpMethod.Get, path), ct);

    public Task<ApiResult<T>> PostAsync<T>(string path, object body, CancellationToken ct) =>
        SendAsync<T>(AdminApiOptions.WriteClient, new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body, options: Json)
        }, ct);

    public Task<ApiResult<T>> PutAsync<T>(string path, object body, CancellationToken ct) =>
        SendAsync<T>(AdminApiOptions.WriteClient, new HttpRequestMessage(HttpMethod.Put, path)
        {
            Content = JsonContent.Create(body, options: Json)
        }, ct);

    public Task<ApiResult<bool>> DeleteAsync(string path, CancellationToken ct) =>
        SendAsync<bool>(AdminApiOptions.WriteClient, new HttpRequestMessage(HttpMethod.Delete, path), ct);

    private async Task<ApiResult<T>> SendAsync<T>(string clientName, HttpRequestMessage request, CancellationToken ct)
    {
        var client = factory.CreateClient(clientName);

        if (client.BaseAddress is null)
            return ApiResult<T>.Failure(0, "The API address is not configured. Set AdminApi:BaseAddress.");

        if (!client.DefaultRequestHeaders.Contains(AdminApiOptions.HeaderName))
            return ApiResult<T>.Failure(0,
                clientName == AdminApiOptions.WriteClient
                    ? "No read-write API key is configured. Set AdminApi:ReadWriteKey in User Secrets."
                    : "No read-only API key is configured. Set AdminApi:ReadOnlyKey in User Secrets.");

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, ct);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            // The key is never in the message, and the exception carries none.
            log.LogWarning(e, "The API at {Address} could not be reached.", client.BaseAddress);
            return ApiResult<T>.Failure(0, $"The API at {client.BaseAddress} could not be reached.");
        }

        var status = (int)response.StatusCode;

        if (response.IsSuccessStatusCode)
        {
            if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength is 0 or null)
                return ApiResult<T>.Success(default, status);

            try
            {
                return ApiResult<T>.Success(await response.Content.ReadFromJsonAsync<T>(Json, ct), status);
            }
            catch (JsonException e)
            {
                log.LogWarning(e, "The API answered {Status} with a body that could not be read.", status);
                return ApiResult<T>.Failure(status, "The API answered with something unexpected.");
            }
        }

        // Read the body once: a response stream can only be consumed properly the first time.
        var body = await response.Content.ReadAsStringAsync(ct);
        var (message, fields) = Describe(body, status);
        return ApiResult<T>.Failure(status, message, fields);
    }

    /// <summary>Turns an error body into a sentence and, where there is one, a field-by-field list.</summary>
    private static (string Message, IDictionary<string, string[]>? Fields) Describe(string body, int status)
    {
        string? detail = null;
        string? title = null;
        IDictionary<string, string[]>? fields = null;

        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(body, Json);
                detail = problem?.Detail;
                title = problem?.Title;
                if (problem?.Errors.Count > 0) fields = problem.Errors;
            }
            catch (JsonException)
            {
                // Not a problem document. Fall through to the status-based wording.
            }
        }

        if (!string.IsNullOrWhiteSpace(detail)) return (detail!, fields);

        var message = status switch
        {
            400 when fields is { Count: > 0 } => "Some of those values were not accepted.",
            401 => "The API rejected the key. Check AdminApi:ReadOnlyKey and AdminApi:ReadWriteKey.",
            403 => "That key is not allowed to make this change. A read-write key is needed.",
            404 => "Not found.",
            409 => "That change conflicts with what is already stored.",
            _ => !string.IsNullOrWhiteSpace(title) ? title! : $"The API answered {status}."
        };

        return (message, fields);
    }
}
