using MongoDB.Bson;

namespace TheRoundRobin.Api.Templates;

/// <summary>
/// The connection-flow template: clients down the left, a proxy in the middle, one server on the
/// right, with timed packets and captions underneath.
///
/// <para>
/// Every rule below was read off the renderer in
/// TheRoundRobin/Resources/Raw/js/templates/connection-flow.js. Where the renderer would throw,
/// draw nothing, or draw something wrong, this refuses the content and says why. Three traps in
/// particular, each of which produces a silently broken animation rather than an error:
/// </para>
/// <list type="bullet">
/// <item>a packet's "link" is either the literal "server" or the id of a client; any other value
/// makes the renderer look up an undefined index and place the packet at NaN;</item>
/// <item>a packet with start equal to end divides by zero in the easing;</item>
/// <item>"parts" must be ascending from 0, because the caption counter walks it in order to work
/// out "Part n of m".</item>
/// </list>
/// </summary>
public sealed class ConnectionFlowSchema : ITemplateSchema
{
    public string Name => "connection-flow";

    public string Summary =>
        "Clients on the left, a proxy in the middle, one server on the right, with timed packets " +
        "and captions. Suits connection handling, load balancing and proxy behaviour.";

    // ---------------------------------------------------------------- validation

    public IReadOnlyList<TemplateProblem> Validate(BsonDocument? c)
    {
        var p = new List<TemplateProblem>();
        if (c is null || c.ElementCount == 0)
        {
            p.Add(new("content", "There is no animation content."));
            return p;
        }

        var duration = Num(c, "duration");
        if (duration is null) p.Add(new("content.duration", "Required: the length of the animation in seconds."));
        else if (duration <= 0) p.Add(new("content.duration", "Must be greater than zero."));

        var end = duration ?? double.MaxValue;
        void Within(string path, double? t)
        {
            if (t is null) return;
            if (t < 0) p.Add(new(path, "A time cannot be negative."));
            else if (t > end) p.Add(new(path, $"Time {t} is past the animation's duration of {end}."));
        }

        // ---- labels
        var labels = Doc(c, "labels");
        if (labels is null) p.Add(new("content.labels", "Required: { client, server, showAt }."));
        else
        {
            if (Str(labels, "client") is null) p.Add(new("content.labels.client", "Required, e.g. \"CLIENT SIDE\"."));
            if (Str(labels, "server") is null) p.Add(new("content.labels.server", "Required, e.g. \"SERVER SIDE\"."));
            if (Num(labels, "showAt") is null) p.Add(new("content.labels.showAt", "Required: when the two side labels fade in."));
            else Within("content.labels.showAt", Num(labels, "showAt"));
        }

        // ---- clients
        var clients = Arr(c, "clients");
        var ids = new List<string>();
        if (clients is null || clients.Count == 0)
            p.Add(new("content.clients", "Required: at least one client. They are laid out top to bottom on the left."));
        else
        {
            for (var i = 0; i < clients.Count; i++)
            {
                var at = $"content.clients[{i}]";
                if (clients[i] is not BsonDocument cl) { p.Add(new(at, "Must be an object.")); continue; }

                var id = Str(cl, "id");
                if (id is null) p.Add(new($"{at}.id", "Required: packets refer to a client by this id."));
                else if (ids.Contains(id)) p.Add(new($"{at}.id", $"\"{id}\" is used by an earlier client; ids must be unique."));
                else ids.Add(id);

                if (Str(cl, "name") is null) p.Add(new($"{at}.name", "Required: the bold line in the box, e.g. \"Client A\"."));
                if (Str(cl, "address") is null) p.Add(new($"{at}.address", "Required: the small line, e.g. \"10.1.1.11\"."));

                var appear = Num(cl, "appearAt");
                if (appear is null) p.Add(new($"{at}.appearAt", "Required: when the box fades in. The fade takes 0.6s."));
                else Within($"{at}.appearAt", appear);

                var active = Pair(cl, "active");
                if (active is null) p.Add(new($"{at}.active", "Required: [from, to], when this client is highlighted."));
                else
                {
                    Within($"{at}.active[0]", active.Value.Item1);
                    Within($"{at}.active[1]", active.Value.Item2);
                    if (active.Value.Item1 > active.Value.Item2)
                        p.Add(new($"{at}.active", "The first value must not be after the second."));
                }

                var link = Doc(cl, "link");
                if (link is null) p.Add(new($"{at}.link", "Required: { startAt, upAt } for the line to the proxy."));
                else
                {
                    var s = Num(link, "startAt"); var u = Num(link, "upAt");
                    if (s is null) p.Add(new($"{at}.link.startAt", "Required: the line appears faint at this time."));
                    if (u is null) p.Add(new($"{at}.link.upAt", "Required: the line becomes solid and counts as an established TCP connection."));
                    Within($"{at}.link.startAt", s); Within($"{at}.link.upAt", u);
                    if (s is not null && u is not null && s > u)
                        p.Add(new($"{at}.link", "startAt must not be after upAt."));
                }
            }
        }

        // ---- proxy
        var proxy = Doc(c, "proxy");
        if (proxy is null) p.Add(new("content.proxy", "Required: the middle box."));
        else
        {
            if (Str(proxy, "name") is null) p.Add(new("content.proxy.name", "Required, e.g. \"BIG-IP\"."));
            if (Str(proxy, "listener") is null) p.Add(new("content.proxy.listener", "Required, e.g. \"vs_web :443\"."));
            if (Str(proxy, "profile") is null) p.Add(new("content.proxy.profile", "Required: the pill text, e.g. \"+ oneconnect\"."));
            var appear = Num(proxy, "appearAt");
            if (appear is null) p.Add(new("content.proxy.appearAt", "Required."));
            else Within("content.proxy.appearAt", appear);
            if (Num(proxy, "idleFrom") is null)
                p.Add(new("content.proxy.idleFrom", "Required: when the idle counter starts showing."));
            else Within("content.proxy.idleFrom", Num(proxy, "idleFrom"));
            Intervals(p, proxy, "content.proxy.processing", "processing", end, required: false);
            Intervals(p, proxy, "content.proxy.profileHighlight", "profileHighlight", end, required: false);
        }

        // ---- server
        var server = Doc(c, "server");
        if (server is null) p.Add(new("content.server", "Required: the box on the right."));
        else
        {
            if (Str(server, "name") is null) p.Add(new("content.server.name", "Required, e.g. \"Pool member\"."));
            if (Str(server, "address") is null) p.Add(new("content.server.address", "Required, e.g. \"10.2.0.21:80\"."));
            if (Str(server, "noteIdle") is null) p.Add(new("content.server.noteIdle", "Required: the note under the server when it is not in use."));
            if (Str(server, "noteBusy") is null) p.Add(new("content.server.noteBusy", "Required: the note while it is in use."));
            var appear = Num(server, "appearAt");
            if (appear is null) p.Add(new("content.server.appearAt", "Required."));
            else Within("content.server.appearAt", appear);
            if (Num(server, "noteFrom") is null) p.Add(new("content.server.noteFrom", "Required: when the note starts showing."));
            else Within("content.server.noteFrom", Num(server, "noteFrom"));

            var link = Doc(server, "link");
            if (link is null) p.Add(new("content.server.link", "Required: { startAt, upAt }."));
            else
            {
                var s = Num(link, "startAt"); var u = Num(link, "upAt");
                if (s is null) p.Add(new("content.server.link.startAt", "Required."));
                if (u is null) p.Add(new("content.server.link.upAt", "Required."));
                Within("content.server.link.startAt", s); Within("content.server.link.upAt", u);
                if (s is not null && u is not null && s > u)
                    p.Add(new("content.server.link", "startAt must not be after upAt."));
            }
            Intervals(p, server, "content.server.inUse", "inUse", end, required: false);
            Intervals(p, server, "content.server.highlight", "highlight", end, required: false);
        }

        // ---- packets
        var packets = Arr(c, "packets");
        if (packets is null) p.Add(new("content.packets", "Required: an array, which may be empty."));
        else
            for (var i = 0; i < packets.Count; i++)
            {
                var at = $"content.packets[{i}]";
                if (packets[i] is not BsonDocument pk) { p.Add(new(at, "Must be an object.")); continue; }

                var link = Str(pk, "link");
                if (link is null)
                    p.Add(new($"{at}.link", "Required: \"server\", or the id of one of content.clients."));
                else if (link != "server" && !ids.Contains(link))
                    p.Add(new($"{at}.link", $"\"{link}\" is neither \"server\" nor a client id. " +
                        $"Known client ids: {(ids.Count == 0 ? "none" : string.Join(", ", ids))}. " +
                        "The renderer would place this packet off the stage."));

                var dir = Str(pk, "dir");
                if (dir is null) p.Add(new($"{at}.dir", "Required: \"in\" (towards the proxy) or \"out\" (away from it)."));
                else if (dir is not ("in" or "out")) p.Add(new($"{at}.dir", $"\"{dir}\" is not valid; use \"in\" or \"out\"."));

                if (Str(pk, "label") is null) p.Add(new($"{at}.label", "Required: the text above the packet, e.g. \"SYN\"."));

                var s = Num(pk, "start"); var e = Num(pk, "end");
                if (s is null) p.Add(new($"{at}.start", "Required."));
                if (e is null) p.Add(new($"{at}.end", "Required."));
                Within($"{at}.start", s); Within($"{at}.end", e);
                if (s is not null && e is not null && e <= s)
                    p.Add(new($"{at}.end", "Must be greater than start: the renderer divides by (end - start)."));
            }

        // ---- captions
        var captions = Arr(c, "captions");
        if (captions is null || captions.Count == 0)
            p.Add(new("content.captions", "Required: at least one caption."));
        else
        {
            double? previous = null;
            var first = captions[0] as BsonDocument;
            if (first is not null && Num(first, "at") is > 0)
                p.Add(new("content.captions[0].at", "The first caption must be at 0, otherwise nothing is shown before it."));

            for (var i = 0; i < captions.Count; i++)
            {
                var at = $"content.captions[{i}]";
                if (captions[i] is not BsonDocument cap) { p.Add(new(at, "Must be an object.")); continue; }
                if (Str(cap, "text") is null) p.Add(new($"{at}.text", "Required."));
                var t = Num(cap, "at");
                if (t is null) p.Add(new($"{at}.at", "Required: when this caption replaces the previous one."));
                else
                {
                    Within($"{at}.at", t);
                    if (previous is not null && t < previous)
                        p.Add(new($"{at}.at", "Captions must be in ascending order of time."));
                    previous = t;
                }
            }
        }

        // ---- parts
        var parts = Arr(c, "parts");
        if (parts is null || parts.Count == 0)
            p.Add(new("content.parts", "Required: the chapter start times, beginning with 0. Shown as \"Part n of m\"."));
        else
        {
            if (Number(parts[0]) is not 0)
                p.Add(new("content.parts[0]", "Must be 0: it is the start of the first part."));
            double? previous = null;
            for (var i = 0; i < parts.Count; i++)
            {
                var t = Number(parts[i]);
                if (t is null) { p.Add(new($"content.parts[{i}]", "Must be a number.")); continue; }
                Within($"content.parts[{i}]", t);
                if (previous is not null && t <= previous)
                    p.Add(new($"content.parts[{i}]", "Part times must increase."));
                previous = t;
            }
        }

        // ---- summary (optional)
        var summary = Doc(c, "summary");
        if (summary is not null)
        {
            var cf = Num(summary, "clientsFrom"); var ct = Num(summary, "clientsTo"); var sf = Num(summary, "serverFrom");
            Within("content.summary.clientsFrom", cf);
            Within("content.summary.clientsTo", ct);
            Within("content.summary.serverFrom", sf);
            if (cf is not null && ct is not null && ct < cf)
                p.Add(new("content.summary.clientsTo", "Must not be before clientsFrom."));
        }

        return p;
    }

    // ---------------------------------------------------------------- helpers

    private static void Intervals(List<TemplateProblem> p, BsonDocument parent, string path, string field,
        double end, bool required)
    {
        if (!parent.TryGetValue(field, out var raw) || raw.IsBsonNull)
        {
            if (required) p.Add(new(path, "Required."));
            return;
        }
        if (raw is not BsonArray list) { p.Add(new(path, "Must be an array of [from, to] pairs.")); return; }

        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] is not BsonArray pair || pair.Count != 2)
            { p.Add(new($"{path}[{i}]", "Must be a pair, [from, to].")); continue; }

            var a = Number(pair[0]); var b = Number(pair[1]);
            if (a is null || b is null) { p.Add(new($"{path}[{i}]", "Both values must be numbers.")); continue; }
            if (a < 0 || b < 0) p.Add(new($"{path}[{i}]", "A time cannot be negative."));
            if (a > end || b > end) p.Add(new($"{path}[{i}]", $"Past the animation's duration of {end}."));
            if (b <= a) p.Add(new($"{path}[{i}]", "The second value must be greater than the first."));
        }
    }

    private static BsonDocument? Doc(BsonDocument d, string f) =>
        d.TryGetValue(f, out var v) && v is BsonDocument sub ? sub : null;

    private static BsonArray? Arr(BsonDocument d, string f) =>
        d.TryGetValue(f, out var v) && v is BsonArray a ? a : null;

    private static string? Str(BsonDocument d, string f) =>
        d.TryGetValue(f, out var v) && v.IsString && v.AsString.Length > 0 ? v.AsString : null;

    private static double? Num(BsonDocument d, string f) =>
        d.TryGetValue(f, out var v) ? Number(v) : null;

    private static double? Number(BsonValue v) => v.IsNumeric ? v.ToDouble() : null;

    private static (double, double)? Pair(BsonDocument d, string f)
    {
        if (!d.TryGetValue(f, out var v) || v is not BsonArray a || a.Count != 2) return null;
        var x = Number(a[0]); var y = Number(a[1]);
        return x is null || y is null ? null : (x.Value, y.Value);
    }

    // ---------------------------------------------------------------- published schema

    public BsonDocument Schema => new()
    {
        ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
        ["title"] = "connection-flow",
        ["description"] =
            "Animation content for the connection-flow template. Times are seconds from the start " +
            "of the animation, as numbers, and every one must fall between 0 and content.duration. " +
            "The stage is 378 x 380 and is scaled to the width of the screen; positions are worked " +
            "out by the renderer, so nothing here is in pixels.",
        ["type"] = "object",
        ["required"] = new BsonArray { "duration", "labels", "clients", "proxy", "server", "packets", "captions", "parts" },
        ["additionalProperties"] = false,
        ["properties"] = new BsonDocument
        {
            ["duration"] = Field("number", "Total length in seconds. Every other time must be within it.", min: 0),
            ["labels"] = new BsonDocument
            {
                ["type"] = "object",
                ["description"] = "The two faint side headings. The renderer appends a live TCP connection count to each.",
                ["required"] = new BsonArray { "client", "server", "showAt" },
                ["properties"] = new BsonDocument
                {
                    ["client"] = Field("string", "Left heading, e.g. \"CLIENT SIDE\"."),
                    ["server"] = Field("string", "Right heading, e.g. \"SERVER SIDE\"."),
                    ["showAt"] = Field("number", "When both fade in.", min: 0)
                }
            },
            ["clients"] = new BsonDocument
            {
                ["type"] = "array",
                ["minItems"] = 1,
                ["description"] =
                    "The boxes down the left, in the order given, spread evenly. One client sits in " +
                    "the middle. Each needs a unique id, because packets refer to it.",
                ["items"] = new BsonDocument
                {
                    ["type"] = "object",
                    ["required"] = new BsonArray { "id", "name", "address", "appearAt", "active", "link" },
                    ["properties"] = new BsonDocument
                    {
                        ["id"] = Field("string", "Unique. A packet's \"link\" uses this value."),
                        ["name"] = Field("string", "Bold line, e.g. \"Client A\"."),
                        ["address"] = Field("string", "Small line, e.g. \"10.1.1.11\"."),
                        ["appearAt"] = Field("number", "When the box fades in, over 0.6s.", min: 0),
                        ["active"] = Interval("When this client is highlighted blue."),
                        ["link"] = new BsonDocument
                        {
                            ["type"] = "object",
                            ["description"] = "The line from this client to the proxy.",
                            ["required"] = new BsonArray { "startAt", "upAt" },
                            ["properties"] = new BsonDocument
                            {
                                ["startAt"] = Field("number", "The line appears faint.", min: 0),
                                ["upAt"] = Field("number", "The line goes solid and counts as one established TCP connection in the left-hand label.", min: 0)
                            }
                        }
                    }
                }
            },
            ["proxy"] = new BsonDocument
            {
                ["type"] = "object",
                ["description"] = "The tall box in the middle. There is exactly one.",
                ["required"] = new BsonArray { "name", "listener", "profile", "appearAt", "idleFrom" },
                ["properties"] = new BsonDocument
                {
                    ["name"] = Field("string", "Bold line, e.g. \"BIG-IP\"."),
                    ["listener"] = Field("string", "Small line, e.g. \"vs_web :443\"."),
                    ["profile"] = Field("string", "Pill text, e.g. \"+ oneconnect\"."),
                    ["appearAt"] = Field("number", "When it fades in.", min: 0),
                    ["idleFrom"] = Field("number", "When the idle counter starts showing. It reads \"idle: 0\" while the server is in use and \"idle: 1\" otherwise.", min: 0),
                    ["processing"] = Intervals("While the proxy is working: its border turns to the accent colour."),
                    ["profileHighlight"] = Intervals("While the profile pill is highlighted.")
                }
            },
            ["server"] = new BsonDocument
            {
                ["type"] = "object",
                ["description"] = "The single box on the right.",
                ["required"] = new BsonArray { "name", "address", "appearAt", "link", "noteIdle", "noteBusy", "noteFrom" },
                ["properties"] = new BsonDocument
                {
                    ["name"] = Field("string", "Bold line, e.g. \"Pool member\"."),
                    ["address"] = Field("string", "Small line, e.g. \"10.2.0.21:80\"."),
                    ["appearAt"] = Field("number", "When it fades in.", min: 0),
                    ["link"] = new BsonDocument
                    {
                        ["type"] = "object",
                        ["required"] = new BsonArray { "startAt", "upAt" },
                        ["properties"] = new BsonDocument
                        {
                            ["startAt"] = Field("number", "The server-side line appears faint.", min: 0),
                            ["upAt"] = Field("number", "It goes solid and the right-hand label reads 1 TCP.", min: 0)
                        }
                    },
                    ["noteIdle"] = Field("string", "Note under the server when it is not in use, e.g. \"Kept open, idle\"."),
                    ["noteBusy"] = Field("string", "Note while it is in use, e.g. \"In use\"."),
                    ["noteFrom"] = Field("number", "When the note starts showing. It also shows during any inUse interval.", min: 0),
                    ["inUse"] = Intervals("While a request is actually on the server connection. Drives the note, the idle counter and the accent colouring."),
                    ["highlight"] = Intervals("While the server is highlighted without being in use.")
                }
            },
            ["packets"] = new BsonDocument
            {
                ["type"] = "array",
                ["description"] =
                    "Dots that travel along a line, with a label above. Only one is drawn at a time: " +
                    "where two overlap, the earlier one in the array wins, so keep them in time order " +
                    "and do not overlap them.",
                ["items"] = new BsonDocument
                {
                    ["type"] = "object",
                    ["required"] = new BsonArray { "link", "dir", "start", "end", "label" },
                    ["properties"] = new BsonDocument
                    {
                        ["link"] = Field("string",
                            "Which line it travels along: the literal \"server\" for the proxy-to-server " +
                            "line, or the id of a client for that client's line. Any other value puts the " +
                            "packet off the stage."),
                        ["dir"] = new BsonDocument
                        {
                            ["type"] = "string",
                            ["enum"] = new BsonArray { "in", "out" },
                            ["description"] = "\"in\" travels towards the proxy, \"out\" away from it."
                        },
                        ["start"] = Field("number", "When it leaves.", min: 0),
                        ["end"] = Field("number", "When it arrives. Must be greater than start.", min: 0),
                        ["label"] = Field("string", "Text above the packet, e.g. \"SYN\" or \"GET /\".")
                    }
                }
            },
            ["captions"] = new BsonDocument
            {
                ["type"] = "array",
                ["minItems"] = 1,
                ["description"] =
                    "The line of narration under the stage. Each caption stays until the next one's " +
                    "time is reached, so they must be in ascending order and the first must be at 0.",
                ["items"] = new BsonDocument
                {
                    ["type"] = "object",
                    ["required"] = new BsonArray { "at", "text" },
                    ["properties"] = new BsonDocument
                    {
                        ["at"] = Field("number", "When this caption takes over.", min: 0),
                        ["text"] = Field("string", "One sentence. Long text wraps and can push the layout about.")
                    }
                }
            },
            ["parts"] = new BsonDocument
            {
                ["type"] = "array",
                ["minItems"] = 1,
                ["description"] =
                    "Chapter start times, ascending, the first being 0. The caption line shows " +
                    "\"Part n of m\" where m is the length of this array.",
                ["items"] = new BsonDocument { ["type"] = "number", ["minimum"] = 0 }
            },
            ["summary"] = new BsonDocument
            {
                ["type"] = "object",
                ["description"] =
                    "Optional closing flourish: lights everything up at the end to recap. Omit it if " +
                    "the animation does not need one.",
                ["properties"] = new BsonDocument
                {
                    ["clientsFrom"] = Field("number", "Every client is highlighted from here.", min: 0),
                    ["clientsTo"] = Field("number", "...until here.", min: 0),
                    ["serverFrom"] = Field("number", "The server and its line stay highlighted from here to the end.", min: 0)
                }
            }
        },
        ["x-rules"] = new BsonArray
        {
            "Every time is in seconds and must be between 0 and content.duration.",
            "A packet's link must be \"server\" or an id present in content.clients.",
            "A packet's end must be strictly greater than its start.",
            "Only one packet is drawn at any instant; do not overlap them.",
            "captions must be ascending and the first must be at 0.",
            "parts must be ascending and start at 0.",
            "An interval is a [from, to] pair with to greater than from.",
            "A client's link.upAt is what the left-hand TCP counter counts, so it is the moment the connection is established.",
            "The point of this template is usually the contrast between the number of client connections and the number of server connections: set the timings so a viewer can see it."
        }
    };

    private static BsonDocument Field(string type, string description, double? min = null)
    {
        var d = new BsonDocument { ["type"] = type, ["description"] = description };
        if (min is not null) d["minimum"] = min.Value;
        return d;
    }

    private static BsonDocument Interval(string description) => new()
    {
        ["type"] = "array",
        ["description"] = description + " A [from, to] pair in seconds.",
        ["minItems"] = 2,
        ["maxItems"] = 2,
        ["items"] = new BsonDocument { ["type"] = "number", ["minimum"] = 0 }
    };

    private static BsonDocument Intervals(string description) => new()
    {
        ["type"] = "array",
        ["description"] = description + " An array of [from, to] pairs in seconds. Optional.",
        ["items"] = Interval("One interval.")
    };
}
