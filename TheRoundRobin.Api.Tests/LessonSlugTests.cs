using System.Text.RegularExpressions;
using TheRoundRobin.Api.Admin;
using Xunit;

namespace TheRoundRobin.Api.Tests;

/// <summary>
/// The slug rule. Two faults put these here, both found by comparing the API with the browser
/// rather than by anything failing: the API kept Unicode letters, so an accented or Cyrillic title
/// produced a slug the Lesson Editor's own validation would reject and that then went into a URL;
/// and the Editor prefixed the vendor while the API did not, so the same lesson got a different
/// name depending on which door it came in by.
/// </summary>
public class LessonSlugTests
{
    private static readonly Regex Shape = new(LessonSlug.Pattern);

    [Theory]
    [InlineData("Understanding OneConnect", "f5-understanding-oneconnect")]
    [InlineData("Caf\u00e9 networking", "f5-cafe-networking")]          // folded, not dropped: cafe, never caf
    [InlineData("SSL/TLS 1.3 \u2014 what changed", "f5-ssl-tls-1-3-what-changed")]
    [InlineData("C++ and C#", "f5-c-and-c")]
    [InlineData("  spaced  out  ", "f5-spaced-out")]
    [InlineData("\u041f\u0440\u0438\u0432\u0435\u0442 BIG-IP", "f5-big-ip")] // nothing ASCII in the first word
    public void A_title_becomes_the_slug_the_editor_shows(string title, string expected) =>
        Assert.Equal(expected, LessonSlug.From(null, "f5", title));

    [Fact]
    public void Every_generated_slug_is_url_safe()
    {
        string[] awkward =
        [
            "Caf\u00e9 networking", "\u041f\u0440\u0438\u0432\u0435\u0442 BIG-IP", "\u65e5\u672c\u8a9e lesson",
            "   ", "!!!", "\u00c5ngstr\u00f6m \u2014 units", "na\u00efve r\u00e9sum\u00e9", "emoji \ud83d\ude00 title"
        ];
        foreach (var t in awkward)
        {
            var slug = LessonSlug.From(null, "f5", t);
            Assert.True(Shape.IsMatch(slug), $"\"{t}\" produced \"{slug}\", which is not a valid slug.");
        }
    }

    [Fact]
    public void A_title_with_no_ascii_at_all_still_yields_something_usable()
    {
        // Nothing survives cleaning but the vendor, which is enough: the caller adds a number
        // when it clashes, so these never collide in the database.
        var slug = LessonSlug.From(null, "f5", "\u65e5\u672c\u8a9e");
        Assert.Equal("f5", slug);
        Assert.True(Shape.IsMatch(slug));
    }

    [Fact]
    public void A_slug_always_starts_with_its_vendor()
    {
        Assert.Equal("f5-oneconnect", LessonSlug.From("oneconnect", "f5", "ignored"));
        Assert.Equal("f5-oneconnect", LessonSlug.From("f5-oneconnect", "f5", "ignored"));
        Assert.Equal("netscaler-some-thing", LessonSlug.From("Some Thing", "netscaler", "ignored"));
        Assert.Equal("cloudflare-cafe", LessonSlug.From("CAF\u00c9", "cloudflare", "ignored"));
    }

    [Fact]
    public void A_slug_that_is_only_the_vendor_is_not_doubled_up()
        => Assert.Equal("f5", LessonSlug.From("f5", "f5", "ignored"));

    [Fact]
    public void An_explicit_slug_wins_over_the_title()
        => Assert.Equal("f5-something-else", LessonSlug.From("something else", "f5", "Understanding OneConnect"));

    [Fact]
    public void A_lesson_with_no_vendor_is_still_given_a_slug()
    {
        var slug = LessonSlug.From(null, null, "Understanding OneConnect");
        Assert.Equal("understanding-oneconnect", slug);
        Assert.True(Shape.IsMatch(slug));
    }

    [Fact]
    public void Nothing_at_all_falls_back_rather_than_returning_empty()
    {
        // With no vendor either, there is nothing to build on and "lesson" is all that is left.
        Assert.Equal("lesson", LessonSlug.From(null, null, null));

        // With a vendor, the vendor is enough: a blank title leaves "f5", exactly as a title with
        // no ASCII in it does. The caller appends a number when that clashes, so these are fine.
        Assert.Equal("f5", LessonSlug.From(null, "f5", "   "));
        Assert.True(Shape.IsMatch(LessonSlug.From(null, "f5", "   ")));
    }

    /// <summary>
    /// Every slug already in rr_insights must survive the rule unchanged. If this ever fails,
    /// a change to the rule would rename a published lesson and orphan it in the app.
    /// </summary>
    [Theory]
    [InlineData("f5", "f5-oneconnect")]
    [InlineData("f5", "f5-vs-precedence")]
    [InlineData("f5", "f5-snat-automap")]
    [InlineData("f5", "f5-least-connections")]
    public void The_slugs_already_published_are_left_exactly_as_they_are(string vendor, string slug)
        => Assert.Equal(slug, LessonSlug.From(slug, vendor, "whatever the title is"));
}
