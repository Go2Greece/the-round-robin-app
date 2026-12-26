namespace TheRoundRobin.Api.Auth;

/// <summary>Names used by the API key scheme, so controllers never spell them out as literals.</summary>
public static class ApiKeyDefaults
{
    public const string Scheme = "ApiKey";
    public const string HeaderName = "X-API-Key";

    /// <summary>Claim carrying what the presented key may do: "read" or "readwrite".</summary>
    public const string AccessClaim = "rr:access";
    public const string ReadAccess = "read";
    public const string ReadWriteAccess = "readwrite";

    /// <summary>Either key will do.</summary>
    public const string ReadPolicy = "ApiRead";

    /// <summary>Only the read-write key will do.</summary>
    public const string WritePolicy = "ApiWrite";
}
