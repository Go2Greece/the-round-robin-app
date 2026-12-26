using MongoDB.Driver;

namespace TheRoundRobin.Api;

/// <summary>
/// The one MongoDB connection the API uses. Registered as a singleton so the mobile content store
/// and the administration stores share a single client and its connection pool.
/// </summary>
public sealed class MongoConnection
{
    public MongoConnection(IConfiguration config)
    {
        var connection = config["Mongo:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException(
                "Mongo:ConnectionString is not set. In Visual Studio right-click the TheRoundRobin.Api project, " +
                "choose Manage User Secrets, and add it there. See README.md.");

        Database = new MongoClient(connection).GetDatabase(config["Mongo:Database"] ?? "Go2Greece");
        Prefix = config["Mongo:CollectionPrefix"] ?? "rr_";
    }

    public IMongoDatabase Database { get; }

    /// <summary>Every collection this product owns is prefixed, so nothing else is ever touched.</summary>
    public string Prefix { get; }

    public IMongoCollection<T> Collection<T>(string name) => Database.GetCollection<T>(Prefix + name);
}
