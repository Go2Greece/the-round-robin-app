namespace TheRoundRobin.Admin.Services;

/// <summary>
/// What came back from the API: the value, or enough about the failure for a page to say something
/// useful. Shared by every administration module, so pages handle errors the same way.
/// </summary>
public sealed class ApiResult<T>
{
    public bool Ok { get; private init; }
    public T? Value { get; private init; }
    public int StatusCode { get; private init; }
    public string? Message { get; private init; }

    /// <summary>Field name to messages, as returned by the API's model validation.</summary>
    public IDictionary<string, string[]> FieldErrors { get; private init; }
        = new Dictionary<string, string[]>();

    public bool NotFound => StatusCode == 404;
    public bool Conflict => StatusCode == 409;

    /// <summary>True when the API could not be reached at all, as opposed to refusing the request.</summary>
    public bool Unreachable => StatusCode == 0;

    public static ApiResult<T> Success(T? value, int status) => new() { Ok = true, Value = value, StatusCode = status };

    public static ApiResult<T> Failure(int status, string? message, IDictionary<string, string[]>? fields = null) =>
        new()
        {
            Ok = false,
            StatusCode = status,
            Message = message,
            FieldErrors = fields ?? new Dictionary<string, string[]>()
        };
}
