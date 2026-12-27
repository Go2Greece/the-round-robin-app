using System.Globalization;
using System.Text;

namespace TheRoundRobin.Api.Admin;

/// <summary>
/// How a lesson's slug is made. This is a rule rather than a detail, so it lives where the rule
/// can be read and tested rather than buried in the store: the same slug must come out whether a
/// person typed the title in the Lesson Editor, the administration API posted one, or the MCP
/// created a brief with no slug at all.
///
/// <para>
/// <c>lesson-editor.js</c> does the same two steps in the browser, in the same order, so the box
/// shows what will be stored. If one side changes the other has to change with it; the tests here
/// are what will notice.
/// </para>
/// </summary>
public static class LessonSlug
{
    /// <summary>The shape every stored slug has, and what the Lesson Editor validates against.</summary>
    public const string Pattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    /// <summary>
    /// Text to slug: lower case, ASCII letters and digits, single hyphens, no leading or trailing
    /// hyphen.
    ///
    /// <para>
    /// Accents are folded rather than dropped, so "Caf\u00e9" gives "cafe" and not "caf": the letter
    /// was meant to be read. This used to test <c>char.IsLetterOrDigit</c>, which is true of every
    /// Unicode letter, so an accented or Cyrillic title produced a slug that failed
    /// <see cref="Pattern"/> - something the Editor could never do, but a brief posted with no
    /// slug could, and the result went straight into a URL.
    /// </para>
    /// </summary>
    public static string Clean(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";

        // Decompose, so an accented letter becomes its base letter followed by a combining mark,
        // then drop the marks: this is what turns "Caf\u00e9" into "Cafe" before anything is filtered.
        var folded = text.Normalize(NormalizationForm.FormD)
            .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark);

        var cleaned = new string([.. folded
            .Select(char.ToLowerInvariant)
            .Select(ch => ch is >= 'a' and <= 'z' or >= '0' and <= '9' ? ch : '-')]);
        return string.Join("-", cleaned.Split('-', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// The slug a lesson should have, before uniqueness is settled. An explicit <paramref name="wanted"/>
    /// is taken as asked and cleaned; otherwise it is made from the vendor and the title.
    ///
    /// <para>
    /// Either way it starts with the vendor. That is Graham's rule, and it is applied here rather
    /// than only in the Lesson Editor because a slug can also arrive from the administration API
    /// or be derived from a brief, and a rule only the browser keeps is not a rule.
    /// </para>
    /// </summary>
    public static string From(string? wanted, string? vendor, string? title)
    {
        var slug = string.IsNullOrWhiteSpace(wanted)
            ? Clean((vendor ?? "") + " " + (title ?? ""))
            : Clean(wanted);
        if (slug.Length == 0) slug = "lesson";

        var prefix = Clean(vendor);
        if (prefix.Length > 0 && slug != prefix && !slug.StartsWith(prefix + "-", StringComparison.Ordinal))
            slug = prefix + "-" + slug;

        return slug;
    }
}
