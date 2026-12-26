namespace TheRoundRobin.Api.Auth;

/// <summary>
/// The two administration API keys, set under "ApiKeys" in configuration.
/// <para>
/// appsettings.json ships them empty on purpose. The real keys belong in Manage User Secrets for a
/// local run, or in the environment variables ApiKeys__ReadOnly and ApiKeys__ReadWrite where the API
/// is hosted. An empty key is treated as not configured and never matches anything.
/// </para>
/// </summary>
public class ApiKeyOptions
{
    /// <summary>Permits GET on the administration endpoints.</summary>
    public string ReadOnly { get; set; } = "";

    /// <summary>Permits GET, POST, PUT and DELETE on the administration endpoints.</summary>
    public string ReadWrite { get; set; } = "";

    /// <summary>
    /// Opens /api/content only: the queue, a lesson's brief, claiming, submitting generated work
    /// and reporting a failure. It carries no administration rights at all, so it cannot approve,
    /// schedule, publish or delete anything. Set it under ApiKeys:ContentGeneration.
    /// </summary>
    public string ContentGeneration { get; set; } = "";
}
