using System.Text.Json.Nodes;

namespace TheRoundRobin.Api.Templates;

/// <summary>
/// Runs the stored rules against a piece of content. Everything here is driven by the rule
/// documents, so a new template adds rules rather than code.
/// </summary>
public static class TemplateRuleEngine
{
    /// <summary>
    /// Resolves a path over the content. A segment ending "[]" fans out across an array, so
    /// "packets[].start" yields one entry per packet, each carrying the path an author would
    /// recognise: content.packets[3].start.
    /// </summary>
    public static List<(string Path, JsonNode? Node)> Walk(JsonNode? root, string path)
    {
        var items = new List<(string, JsonNode?)> { ("content", root) };
        if (string.IsNullOrWhiteSpace(path)) return items;

        foreach (var raw in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            var seg = raw;
            var each = seg.EndsWith("[]", StringComparison.Ordinal);
            if (each) seg = seg[..^2];

            var next = new List<(string, JsonNode?)>();
            foreach (var (p, n) in items)
            {
                var child = seg.Length == 0 ? n : (n as JsonObject)?[seg];
                var cp = seg.Length == 0 ? p : $"{p}.{seg}";
                if (each)
                {
                    if (child is JsonArray arr)
                        for (var i = 0; i < arr.Count; i++) next.Add(($"{cp}[{i}]", arr[i]));
                }
                else next.Add((cp, child));
            }
            items = next;
        }
        return items;
    }

    /// <summary>
    /// Turns a walked array into its elements, so a path that names the array itself works.
    ///
    /// <para>
    /// "parts" points at the array, not at the numbers in it, so an ascending rule written
    /// that way compared one value - the array - which is not a number, and therefore compared
    /// nothing. The rule on every template's parts had been inert since it was written: content
    /// with parts out of order passed. "parts[]" was the only spelling that worked, and nothing
    /// said so. Both work now.
    /// </para>
    /// </summary>
    private static IEnumerable<(string Path, JsonNode? Node)> Spread(List<(string Path, JsonNode? Node)> items)
    {
        foreach (var (p, n) in items)
        {
            if (n is JsonArray arr)
                for (var i = 0; i < arr.Count; i++) yield return ($"{p}[{i}]", arr[i]);
            else
                yield return (p, n);
        }
    }

    private static double? Num(JsonNode? n)
    {
        if (n is not JsonValue v) return null;
        if (v.TryGetValue<double>(out var d)) return d;
        if (v.TryGetValue<int>(out var i)) return i;
        if (v.TryGetValue<long>(out var l)) return l;
        return null;
    }

    private static string? Str(JsonNode? n) =>
        n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    public static IEnumerable<TemplateProblem> Check(JsonNode? content, TemplateRule rule)
    {
        var problems = new List<TemplateProblem>();
        var say = rule.Message;

        switch (rule.Kind?.Trim().ToLowerInvariant())
        {
            // A number inside bounds. The upper bound may come from the content itself, which is
            // how "no time may be past the animation's duration" is expressed without code.
            case "range":
            {
                var max = rule.Max;
                if (rule.MaxPath is { } mp)
                    max = Walk(content, mp).Select(x => Num(x.Node)).FirstOrDefault(v => v is not null) ?? max;

                foreach (var (p, n) in Walk(content, rule.Path))
                {
                    if (Num(n) is not { } v) continue;
                    if (rule.Min is { } min && v < min)
                        problems.Add(new(p, say ?? $"Must not be less than {min}."));
                    else if (max is { } hi && v > hi)
                        problems.Add(new(p, say ?? $"Must not be more than {hi}."));
                }
                break;
            }

            // A value naming something that has to exist: a packet's link naming a client's id.
            case "reference":
            {
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var a in rule.Allowed ?? []) ids.Add(a);
                // More than one source is allowed, comma separated, because a reference is not
                // always to a single list: in hub-and-spokes a message may name the hub, the far
                // party or any spoke, and all three are valid ids.
                foreach (var fp in (rule.FromPath ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    foreach (var (_, n) in Walk(content, fp))
                        if (Str(n) is { } s) ids.Add(s);

                foreach (var (p, n) in Walk(content, rule.Path))
                {
                    if (Str(n) is not { } s) continue;
                    if (!ids.Contains(s))
                        problems.Add(new(p, say ?? $"\"{s}\" is not one of: {string.Join(", ", ids.Order())}."));
                }
                break;
            }

            // Two fields of the same object compared: a packet's end against its start. Equal ends
            // are the fault worth catching, because the renderer divides by the difference.
            case "compare":
            {
                foreach (var (p, n) in Walk(content, rule.Path))
                {
                    if (n is not JsonObject o) continue;
                    if (Num(o[rule.Left ?? ""]) is not { } a || Num(o[rule.Right ?? ""]) is not { } b) continue;
                    var ok = rule.Op switch
                    {
                        ">" => a > b, ">=" => a >= b, "<" => a < b, "<=" => a <= b,
                        "!=" => Math.Abs(a - b) > double.Epsilon, _ => true
                    };
                    if (!ok)
                        problems.Add(new($"{p}.{rule.Left}",
                            say ?? $"{rule.Left} must be {rule.Op} {rule.Right}."));
                }
                break;
            }

            case "ascending":
            {
                // Ascending WITHIN each list, not across all of them. A path that fans out
                // through two arrays - members[].probes[].at - emits every member's probes as
                // one long run, and comparing straight down it says member 2's first probe
                // goes backwards from member 1's last. It does not: they are different
                // members. That made "A member's probes must be in time order" impossible to
                // satisfy, so no content could be written for the template at all.
                //
                // The group is the path up to its last index, so members[0].probes and
                // members[1].probes are counted apart while captions[].at and parts, which
                // fan out once, stay a single run as before.
                double? prev = null;
                string? group = null;

                foreach (var (p, n) in Spread(Walk(content, rule.Path)))
                {
                    if (Num(n) is not { } v) continue;

                    var cut = p.LastIndexOf('[');
                    var here = cut < 0 ? "" : p[..cut];
                    if (here != group) { group = here; prev = null; }

                    if (prev is { } before && (rule.Strict ? v <= before : v < before))
                        problems.Add(new(p, say ?? "Must be in ascending order."));
                    prev = v;
                }
                break;
            }

            case "startsat":
            {
                var first = Walk(content, rule.Path).Select(x => (x.Path, Val: Num(x.Node)))
                                                    .FirstOrDefault(x => x.Val is not null);
                if (first.Val is { } v && rule.Value is { } want && Math.Abs(v - want) > double.Epsilon)
                    problems.Add(new(first.Path, say ?? $"The first must be {want}."));
                break;
            }

            // Spans that must not run at the same time, for a renderer that draws one at a time.
            case "nooverlap":
            {
                var spans = new List<(string P, double S, double E)>();
                foreach (var (p, n) in Walk(content, rule.Path))
                {
                    if (n is not JsonObject o) continue;
                    if (Num(o[rule.Start ?? "start"]) is not { } s || Num(o[rule.End ?? "end"]) is not { } e) continue;
                    spans.Add((p, s, e));
                }
                var ordered = spans.OrderBy(x => x.S).ToList();
                for (var i = 1; i < ordered.Count; i++)
                    if (ordered[i].S < ordered[i - 1].E)
                        problems.Add(new(ordered[i].P,
                            say ?? "Overlaps the one before it; only one is drawn at a time."));
                break;
            }

            // How many entries are missing a field. Bounds rather than one exact number, because
            // "at most one winner" and "at least one winner" are different faults that deserve
            // different sentences: one says you have two, the other says you have none.
            case "countwhere":
            {
                var found = Walk(content, rule.Path)
                    .Count(x => x.Node is JsonObject o && o[rule.Field ?? ""] is null);
                var where = $"content.{rule.Path}";
                if (rule.Exactly is { } ex && found != ex)
                    problems.Add(new(where, say ?? $"Expected exactly {ex}, found {found}."));
                if (rule.Min is { } mn && found < mn)
                    problems.Add(new(where, say ?? $"Expected at least {mn}, found {found}."));
                if (rule.Max is { } mx && found > mx)
                    problems.Add(new(where, say ?? $"Expected at most {mx}, found {found}."));
                break;
            }

            // An array that has to be as long as another: a table row needs one cell per column,
            // which a schema cannot say because the length depends on the rest of the content.
            case "samelength":
            {
                var want = Walk(content, rule.FromPath ?? "").Count;
                foreach (var (p, n) in Walk(content, rule.Path))
                {
                    if (n is not JsonArray arr) continue;
                    if (arr.Count != want)
                        problems.Add(new(p, say ?? $"Needs {want} to match {rule.FromPath}, but has {arr.Count}."));
                }
                break;
            }
        }

        return problems;
    }
}
