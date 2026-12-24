namespace TheRoundRobin.Api.Controllers;

internal static class Input
{
    /// <summary>Slugs, vendor ids and alert types are short lower-case words with hyphens. Anything else is treated as absent.</summary>
    public static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        value = value.Trim().ToLowerInvariant();
        return value.Length <= 80 && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_') ? value : null;
    }
}
