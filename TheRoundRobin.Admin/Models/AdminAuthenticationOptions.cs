namespace TheRoundRobin.Admin.Models;

/// <summary>
/// The single administrator sign-in. Set under "AdminAuthentication" in configuration.
/// <para>
/// PasswordHash holds a hash produced by ASP.NET Core's PasswordHasher, never the password
/// itself. appsettings.json ships it empty on purpose: the real hash belongs in Manage User
/// Secrets for a local run, or in the environment variable
/// AdminAuthentication__PasswordHash where the site is hosted.
/// </para>
/// </summary>
public class AdminAuthenticationOptions
{
    public string PasswordHash { get; set; } = "";

    /// <summary>How long a sign-in lasts before it has to be repeated.</summary>
    public TimeSpan SessionLength { get; set; } = TimeSpan.FromHours(8);

    /// <summary>Failed attempts allowed from one address inside <see cref="AttemptWindow"/>.</summary>
    public int MaxAttempts { get; set; } = 5;

    public TimeSpan AttemptWindow { get; set; } = TimeSpan.FromMinutes(5);
}
