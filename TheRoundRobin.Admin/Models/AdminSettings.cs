namespace TheRoundRobin.Admin.Models;

/// <summary>Settings for the admin site. Set in appsettings.json under "Admin".</summary>
public class AdminSettings
{
    public string Publisher { get; set; } = "";
    public string PublisherUrl { get; set; } = "";

    /// <summary>
    /// Where the read-only API lives, e.g. http://localhost:5080 for a local run.
    /// Every read and write goes through the API. This site never opens a connection to
    /// MongoDB Atlas itself.
    /// </summary>
    public string ApiBase { get; set; } = "";
}
