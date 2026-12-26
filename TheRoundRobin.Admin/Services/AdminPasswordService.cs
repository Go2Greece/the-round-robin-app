using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Services;

/// <summary>
/// Checks the administrator password against the configured hash, using the hashing that
/// ships with ASP.NET Core. There is no user store: the hash is the whole credential.
/// </summary>
public class AdminPasswordService(IOptions<AdminAuthenticationOptions> options)
{
    // PasswordHasher needs a user type but never reads it, so a plain object will do.
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly object Subject = new();

    /// <summary>False when no hash is configured, in which case nobody can sign in.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.PasswordHash);

    public bool Verify(string password)
    {
        if (!IsConfigured || string.IsNullOrEmpty(password)) return false;

        try
        {
            var result = Hasher.VerifyHashedPassword(Subject, options.Value.PasswordHash, password);
            return result is PasswordVerificationResult.Success
                          or PasswordVerificationResult.SuccessRehashNeeded;
        }
        catch (FormatException)
        {
            // A malformed hash in configuration is a setup mistake, not a sign-in failure.
            return false;
        }
    }

    /// <summary>Produces a hash to paste into configuration. Used by the "hash" command.</summary>
    public static string Hash(string password) => Hasher.HashPassword(Subject, password);
}
