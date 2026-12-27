using MongoDB.Bson;
using MongoDB.Driver;
using TheRoundRobin.Api.Templates;
using Xunit;

namespace TheRoundRobin.Api.Tests;

/// <summary>
/// The schemas are only correct if they accept the lessons that already render in the app. These
/// read the real documents and assert the validators find nothing wrong with them: a failure here
/// means the schema is wrong, not the content.
/// </summary>
public class TemplateSchemaTests
{
    private static IMongoCollection<BsonDocument> Insights()
    {
        var url = Environment.GetEnvironmentVariable("Mongo__ConnectionString") ?? "mongodb://127.0.0.1:27017";
        var db = Environment.GetEnvironmentVariable("Mongo__Database") ?? "rr_admin_test";
        return new MongoClient(url).GetDatabase(db).GetCollection<BsonDocument>("rr_insights");
    }

    /// <summary>
    /// Templates now live in rr_templates, so the tests read them from there like everything else
    /// does. That is the point of the change and worth having the tests exercise: if a template
    /// were missing from the database, these would fail rather than quietly validate against a
    /// copy compiled into the test assembly.
    /// </summary>
    private static DatabaseTemplateSchema Template(string name)
    {
        var url = Environment.GetEnvironmentVariable("Mongo__ConnectionString") ?? "mongodb://127.0.0.1:27017";
        var dbName = Environment.GetEnvironmentVariable("Mongo__Database") ?? "rr_admin_test";
        var doc = new MongoClient(url).GetDatabase(dbName)
            .GetCollection<TemplateDocument>("rr_templates")
            .Find(Builders<TemplateDocument>.Filter.Eq(d => d.Name, name))
            .FirstOrDefault();
        Assert.True(doc is not null,
            $"rr_templates has no \"{name}\". Seed it with database/seed-templates.js.");
        return new DatabaseTemplateSchema(doc!);
    }

    private sealed class Seeded : ITemplateSource
    {
        private readonly IReadOnlyCollection<ITemplateSchema> _all =
            [Template("connection-flow"), Template("worked-table"),
             Template("sequence-ladder"), Template("hub-and-spokes")];
        public IReadOnlyCollection<ITemplateSchema> Current() => _all;
        public void Forget() { }
    }

    private static readonly TemplateRegistry Registry = new(new Seeded());

    [Fact]
    public void Every_existing_lesson_passes_its_own_template()
    {
        // Only lessons that have content. A brief waiting to be generated has none yet, which is
        // a normal state now that a brief can be written before anything is drawn for it, and the
        // zz- fixtures other test classes create and remove while this runs are excluded too.
        var docs = Insights()
            .Find(Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Not(Builders<BsonDocument>.Filter.Regex("slug", "^zz-")),
                Builders<BsonDocument>.Filter.Exists("content"),
                Builders<BsonDocument>.Filter.Ne("content", BsonNull.Value)))
            .ToList();
        Assert.NotEmpty(docs);

        var failures = new List<string>();
        foreach (var d in docs)
        {
            var template = d.GetValue("template", BsonNull.Value).ToString();
            var content = d.TryGetValue("content", out var c) && c is BsonDocument cd ? cd : null;
            var problems = Registry.Validate(template, content);
            if (problems.Count > 0)
                failures.Add($"{d.GetValue("slug", "?")} ({template}): " +
                             string.Join("; ", problems.Select(x => x.ToString())));
        }

        Assert.True(failures.Count == 0,
            "These lessons already render in the app but the schema rejects them:\n" + string.Join("\n", failures));
    }

    [Fact]
    public void Both_templates_are_registered_and_publish_a_schema()
    {
        Assert.True(Registry.Knows("connection-flow"));
        Assert.True(Registry.Knows("worked-table"));
        Assert.False(Registry.Knows("no-such-template"));

        foreach (var s in Registry.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(s.Summary));
            Assert.True(s.Schema.Contains("properties"), $"{s.Name} publishes no properties.");
            Assert.True(s.Schema.Contains("x-rules"), $"{s.Name} publishes no rules.");
        }
    }

    [Fact]
    public void An_unknown_template_is_reported_once_not_as_a_cascade()
    {
        var problems = Registry.Validate("made-up", new BsonDocument());
        Assert.Single(problems);
        Assert.Contains("not a template", problems[0].Message);
    }

    // ---- the traps that produce a silently broken animation rather than an error ----

    [Fact]
    public void A_packet_pointing_at_no_such_client_is_refused()
    {
        var c = OneConnect();
        c["packets"].AsBsonArray[0].AsBsonDocument["link"] = "nobody";
        var problems = Template("connection-flow").Validate(c);
        Assert.Contains(problems, x => x.Path == "content.packets[0].link");
    }

    [Fact]
    public void A_packet_with_no_duration_is_refused_because_the_renderer_divides_by_it()
    {
        var c = OneConnect();
        var pk = c["packets"].AsBsonArray[0].AsBsonDocument;
        pk["end"] = pk["start"];
        var problems = Template("connection-flow").Validate(c);
        Assert.Contains(problems, x => x.Path == "content.packets[0].end");
    }

    [Fact]
    public void Parts_must_start_at_zero_and_ascend()
    {
        var c = OneConnect();
        c["parts"] = new BsonArray { 5, 3 };
        var problems = Template("connection-flow").Validate(c);
        Assert.Contains(problems, x => x.Path == "content.parts[0]");
        Assert.Contains(problems, x => x.Path == "content.parts[1]");
    }

    [Fact]
    public void A_time_past_the_duration_is_refused()
    {
        var c = OneConnect();
        c["captions"].AsBsonArray[0].AsBsonDocument["at"] = 9999;
        var problems = Template("connection-flow").Validate(c);
        Assert.Contains(problems, x => x.Path == "content.captions[0].at");
    }

    [Fact]
    public void Worked_table_needs_exactly_one_winner()
    {
        var c = Precedence();
        foreach (var r in c["rows"].AsBsonArray) r.AsBsonDocument["outAt"] = BsonNull.Value;
        var problems = Template("worked-table").Validate(c);
        Assert.Contains(problems, x => x.Message.Contains("only one can win"));

        c = Precedence();
        foreach (var r in c["rows"].AsBsonArray) r.AsBsonDocument["outAt"] = 1;
        problems = Template("worked-table").Validate(c);
        Assert.Contains(problems, x => x.Message.Contains("outAt: null"));
    }

    [Fact]
    public void Worked_table_rows_need_one_cell_per_column()
    {
        var c = Precedence();
        c["rows"].AsBsonArray[0].AsBsonDocument["cells"].AsBsonArray.RemoveAt(0);
        var problems = Template("worked-table").Validate(c);
        Assert.Contains(problems, x => x.Path == "content.rows[0].cells");
    }

    [Fact]
    public void Empty_content_is_reported_plainly()
    {
        Assert.Contains(Template("connection-flow").Validate(null), x => x.Path == "content");
        Assert.Contains(Template("worked-table").Validate(new BsonDocument()), x => x.Path == "content");
    }

    private static BsonDocument Load(string slug)
    {
        var d = Insights().Find(Builders<BsonDocument>.Filter.Eq("slug", slug)).FirstOrDefault();
        Assert.True(d is not null, $"The test database has no lesson with slug {slug}.");
        return d!["content"].AsBsonDocument.DeepClone().AsBsonDocument;
    }

    private static BsonDocument OneConnect() => Load("f5-oneconnect");
    private static BsonDocument Precedence() => Load("f5-vs-precedence");
}
