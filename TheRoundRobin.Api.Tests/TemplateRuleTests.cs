using System.Text.Json.Nodes;
using TheRoundRobin.Api.Templates;
using Xunit;

namespace TheRoundRobin.Api.Tests;

/// <summary>
/// The rule engine on its own, without a database.
///
/// <para>
/// These exist because of one fault that made a whole template unusable: "ascending" compared
/// every value the path reached as a single run, so a path fanning out through two arrays -
/// members[].probes[].at - read member 2's first probe as going backwards from member 1's last.
/// It did not; they are different members. Nothing could be written for that template, and the
/// message it gave ("A member's probes must be in time order") described content that was
/// already in time order.
/// </para>
/// </summary>
public class TemplateRuleTests
{
    private static JsonNode Content(string json) => JsonNode.Parse(json)!;

    private static TemplateRule Ascending(string path) =>
        new() { Kind = "ascending", Path = path, Message = "Must be in time order." };

    [Fact]
    public void Probes_are_ordered_within_each_member_not_across_them()
    {
        // Each member's probes ascend. Across members they restart, which is what a second
        // member IS, and must not be read as going backwards.
        var content = Content("""
        {
          "members": [
            { "id": "m1", "probes": [ {"at": 3}, {"at": 8}, {"at": 13} ] },
            { "id": "m2", "probes": [ {"at": 3}, {"at": 8}, {"at": 13} ] },
            { "id": "m3", "probes": [ {"at": 5}, {"at": 10} ] }
          ]
        }
        """);

        var problems = TemplateRuleEngine.Check(content, Ascending("members[].probes[].at")).ToList();

        Assert.Empty(problems);
    }

    [Fact]
    public void A_member_whose_own_probes_go_backwards_is_still_caught()
    {
        // The rule must still do its job: this is the fault it was written to find.
        var content = Content("""
        {
          "members": [
            { "id": "m1", "probes": [ {"at": 3}, {"at": 8}, {"at": 13} ] },
            { "id": "m2", "probes": [ {"at": 3}, {"at": 20}, {"at": 9} ] }
          ]
        }
        """);

        var problems = TemplateRuleEngine.Check(content, Ascending("members[].probes[].at")).ToList();

        var one = Assert.Single(problems);
        Assert.Contains("members[1].probes[2]", one.Path);
    }

    [Fact]
    public void A_path_that_fans_out_once_is_still_one_run()
    {
        // captions[].at and parts have no second array, so they must behave exactly as before:
        // one sequence, compared straight through.
        var ok = Content("""{ "captions": [ {"at": 0}, {"at": 33}, {"at": 49} ] }""");
        Assert.Empty(TemplateRuleEngine.Check(ok, Ascending("captions[].at")));

        var bad = Content("""{ "captions": [ {"at": 0}, {"at": 49}, {"at": 33} ] }""");
        Assert.Single(TemplateRuleEngine.Check(bad, Ascending("captions[].at")));
    }

    [Fact]
    public void A_bare_array_of_numbers_is_one_run()
    {
        Assert.Empty(TemplateRuleEngine.Check(Content("""{ "parts": [0, 33, 49, 63] }"""), Ascending("parts")));
        Assert.Single(TemplateRuleEngine.Check(Content("""{ "parts": [0, 49, 33] }"""), Ascending("parts")));
    }
}
