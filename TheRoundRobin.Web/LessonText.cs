using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace TheRoundRobin.Web;

/// <summary>
/// The same inline marks the app draws, for the website's copy of a lesson.
///
/// <para>
/// The app runs <c>RR.rich</c> over every paragraph, so a lesson written with `backticks` shows
/// inline code on a phone. Without this the page printed the backticks, which told the reader
/// the author had made a typing mistake rather than that this was a value to type.
/// </para>
/// <para>
/// It encodes first and marks up second, so nothing a lesson contains can become markup: the
/// body is author-supplied text and is treated as text.
/// </para>
/// </summary>
public static class LessonText
{
    public static IHtmlContent Rich(string? paragraph)
    {
        if (string.IsNullOrEmpty(paragraph)) return HtmlString.Empty;

        var encoded = HtmlEncoder.Default.Encode(paragraph);
        var built = new StringBuilder(encoded.Length + 32);
        var open = false;

        foreach (var c in encoded)
        {
            if (c == '`')
            {
                built.Append(open ? "</code>" : "<code>");
                open = !open;
            }
            else built.Append(c);
        }

        // An unclosed backtick is the author's typo, not a reason to emit broken HTML.
        if (open) built.Append("</code>");

        return new HtmlString(built.ToString());
    }
}
