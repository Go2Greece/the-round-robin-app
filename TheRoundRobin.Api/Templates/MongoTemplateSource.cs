using MongoDB.Driver;

namespace TheRoundRobin.Api.Templates;

/// <summary>Where the API gets its templates. One implementation reads rr_templates.</summary>
public interface ITemplateSource
{
    IReadOnlyCollection<ITemplateSchema> Current();
    void Forget();
}

/// <summary>
/// Reads rr_templates and holds the result briefly.
///
/// <para>
/// The cache is short rather than permanent on purpose: a template added or corrected in the
/// database has to take effect without the API being restarted, because needing a restart is the
/// same disease as needing a deployment. Thirty seconds is long enough that validating a page of
/// lessons does not hit the database once per lesson, and short enough that an author who fixes a
/// template sees it work before they wonder whether it saved.
/// </para>
/// </summary>
public sealed class MongoTemplateSource(MongoConnection mongo, ILogger<MongoTemplateSource> log) : ITemplateSource
{
    private static readonly TimeSpan Life = TimeSpan.FromSeconds(30);
    private readonly Lock _gate = new();
    private IReadOnlyCollection<ITemplateSchema>? _cached;
    private DateTime _taken = DateTime.MinValue;

    private IMongoCollection<TemplateDocument> Docs =>
        mongo.Database.GetCollection<TemplateDocument>(mongo.Prefix + "templates");

    public void Forget()
    {
        lock (_gate) { _cached = null; _taken = DateTime.MinValue; }
    }

    public IReadOnlyCollection<ITemplateSchema> Current()
    {
        lock (_gate)
        {
            if (_cached is not null && DateTime.UtcNow - _taken < Life) return _cached;
        }

        IReadOnlyCollection<ITemplateSchema> loaded;
        try
        {
            // Not Eq("published"): a template seeded before the status field existed has no
            // status at all, and Eq would quietly hide it, which reads to an author as "that
            // template does not exist". Only an explicit draft is withheld.
            var docs = Docs.Find(Builders<TemplateDocument>.Filter.Ne(d => d.Status, "draft")).ToList();
            loaded = docs.Select(ITemplateSchema (d) => new DatabaseTemplateSchema(d)).ToList();
        }
        catch (Exception e)
        {
            // A database that cannot be reached must not look like "this template does not exist",
            // which would reject content that is perfectly good. Keep whatever was last known.
            log.LogError(e, "Could not read {Collection}; keeping the templates last loaded.", mongo.Prefix + "templates");
            lock (_gate) { return _cached ?? []; }
        }

        lock (_gate)
        {
            _cached = loaded;
            _taken = DateTime.UtcNow;
            return _cached;
        }
    }
}
