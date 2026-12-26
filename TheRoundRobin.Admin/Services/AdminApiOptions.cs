namespace TheRoundRobin.Admin.Services;

/// <summary>
/// How the admin site reaches the API, set under "AdminApi" in configuration.
/// <para>
/// appsettings.json ships both keys empty on purpose. The real keys belong in Manage User Secrets
/// for a local run, or in the environment variables AdminApi__ReadOnlyKey and
/// AdminApi__ReadWriteKey where the site is hosted. They are only ever sent from the server:
/// no key reaches the browser, the page source or the logs.
/// </para>
/// </summary>
public class AdminApiOptions
{
    public string BaseAddress { get; set; } = "";
    public string ReadOnlyKey { get; set; } = "";
    public string ReadWriteKey { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 15;

    /// <summary>The named HttpClient used for GET.</summary>
    public const string ReadClient = "rr-api-read";

    /// <summary>The named HttpClient used for POST, PUT and DELETE.</summary>
    public const string WriteClient = "rr-api-write";

    public const string HeaderName = "X-API-Key";
}
