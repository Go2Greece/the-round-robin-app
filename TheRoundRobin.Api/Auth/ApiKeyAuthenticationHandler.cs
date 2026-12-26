using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace TheRoundRobin.Api.Auth;

/// <summary>
/// Reads the X-API-Key header and decides which of the two administration keys it is.
/// No header, or one that matches neither key, fails authentication, which ASP.NET Core turns
/// into 401. A key that authenticates but lacks the access a policy asks for becomes 403.
/// </summary>
public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> schemeOptions,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptionsMonitor<ApiKeyOptions> keys)
    : AuthenticationHandler<AuthenticationSchemeOptions>(schemeOptions, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ApiKeyDefaults.HeaderName, out var header))
            return Task.FromResult(AuthenticateResult.NoResult());

        var presented = header.ToString();
        if (string.IsNullOrWhiteSpace(presented))
            return Task.FromResult(AuthenticateResult.Fail("No API key."));

        var configured = keys.CurrentValue;

        // Read-write is checked first so it wins if both keys were set to the same value.
        var access = Matches(presented, configured.ReadWrite) ? ApiKeyDefaults.ReadWriteAccess
                   : Matches(presented, configured.ReadOnly) ? ApiKeyDefaults.ReadAccess
                   : Matches(presented, configured.ContentGeneration) ? ApiKeyDefaults.ContentAccess
                   : null;

        if (access is null)
        {
            // Deliberately not logging the key, nor which of the two was closer.
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, access switch
                {
                    ApiKeyDefaults.ReadWriteAccess => "api-readwrite",
                    ApiKeyDefaults.ContentAccess => "api-content",
                    _ => "api-readonly"
                }),
                new Claim(ApiKeyDefaults.AccessClaim, access)
            ],
            ApiKeyDefaults.Scheme);

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), ApiKeyDefaults.Scheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    /// <summary>
    /// Constant-time comparison. Both sides are hashed first so the comparison takes the same
    /// time whatever the lengths, and the length of the configured key is not revealed.
    /// </summary>
    private static bool Matches(string presented, string configured)
    {
        if (string.IsNullOrWhiteSpace(configured)) return false;

        Span<byte> a = stackalloc byte[32];
        Span<byte> b = stackalloc byte[32];
        SHA256.HashData(Encoding.UTF8.GetBytes(presented), a);
        SHA256.HashData(Encoding.UTF8.GetBytes(configured), b);
        return CryptographicOperations.FixedTimeEquals(a, b);
    }
}
