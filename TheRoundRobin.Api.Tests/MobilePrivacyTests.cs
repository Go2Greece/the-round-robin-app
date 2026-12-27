using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;
using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

namespace TheRoundRobin.Api.Tests;

/// <summary>
/// The mobile endpoints must never carry editorial information.
///
/// <para>
/// This exists because the projection used to be an exclude-list, which made every field added to
/// rr_insights public by default. The first version of the editorial workflow leaked
/// privateInstructions, claimedBy, revisionInstructions and generationError into the public feed
/// the moment a lesson actually had them, and the earlier check passed only because no document
/// did. These tests put editorial fields on a real published lesson first, then look.
/// </para>
/// </summary>
public class MobilePrivacyTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _api;
    private readonly string _slug = "zz-privacy-" + ObjectId.GenerateNewId();

    public MobilePrivacyTests(WebApplicationFactory<Program> api) => _api = api;

    /// <summary>Everything that must never reach a subscriber.</summary>
    private static readonly string[] Internal =
    [
        "privateInstructions", "revisionInstructions", "generationError",
        "claimedBy", "claimedAt", "claimExpiresAt",
        "generatedAt", "reviewedAt", "approvedAt", "version", "status"
    ];

    private IMongoCollection<BsonDocument> Insights()
    {
        var url = Environment.GetEnvironmentVariable("Mongo__ConnectionString") ?? "mongodb://127.0.0.1:27017";
        var db = Environment.GetEnvironmentVariable("Mongo__Database") ?? "rr_admin_test";
        return new MongoClient(url).GetDatabase(db).GetCollection<BsonDocument>("rr_insights");
    }

    public async Task InitializeAsync()
    {
        // A published lesson carrying every internal field, so there is something to leak.
        await Insights().InsertOneAsync(new BsonDocument
        {
            ["slug"] = _slug,
            ["vendor"] = "f5",
            ["vendorLabel"] = "F5 BIG-IP",
            ["product"] = "LTM",
            ["title"] = "ZZ privacy probe",
            ["status"] = "published",
            ["publishDate"] = DateTime.UtcNow.AddDays(-1),
            ["durationSeconds"] = 60,
            ["durationLabel"] = "60 sec",
            ["template"] = "connection-flow",
            ["minAppVersion"] = 1,
            ["content"] = new BsonDocument { ["duration"] = 60 },
            ["body"] = new BsonArray { "A teaching paragraph." },
            ["privateInstructions"] = "INTERNAL BRIEF: never show this to a subscriber.",
            ["revisionInstructions"] = "INTERNAL: fix the third caption.",
            ["generationError"] = "INTERNAL: the generator timed out.",
            ["claimedBy"] = "generator-one",
            ["claimedAt"] = DateTime.UtcNow,
            ["version"] = 7
        });
    }

    public async Task DisposeAsync() =>
        await Insights().DeleteOneAsync(Builders<BsonDocument>.Filter.Eq("slug", _slug));

    [Fact]
    public async Task The_lesson_list_carries_nothing_internal()
    {
        var json = await _api.CreateClient().GetFromJsonAsync<JsonElement>("/api/insights?limit=200");
        AssertClean(json, "the lesson list");
    }

    [Fact]
    public async Task A_single_lesson_carries_nothing_internal()
    {
        var json = await _api.CreateClient().GetFromJsonAsync<JsonElement>($"/api/insights/{_slug}");
        AssertClean(json, "a single lesson");

        // ...while still carrying everything the player needs.
        Assert.True(json.TryGetProperty("content", out _), "The app cannot play a lesson with no content.");
        Assert.True(json.TryGetProperty("body", out _), "The app shows the body text under the animation.");
        Assert.True(json.TryGetProperty("template", out _), "The app picks its renderer by template.");

        // The lesson carries the template that draws it, so the app needs no template catalogue
        // and never has to fetch one separately. The schema and the authoring rules stay behind.
        Assert.True(json.TryGetProperty("templateDoc", out var tpl),
            "The app cannot draw a lesson without the renderer that came with it.");
        Assert.Equal(json.GetProperty("template").GetString(), tpl.GetProperty("name").GetString());
        Assert.False(string.IsNullOrWhiteSpace(tpl.GetProperty("renderer").GetString()));
        Assert.False(tpl.TryGetProperty("schema", out _), "The app has no use for the schema.");
        Assert.False(tpl.TryGetProperty("rules", out _), "The app validates nothing.");
    }

    [Fact]
    public async Task Todays_lesson_carries_nothing_internal()
    {
        var response = await _api.CreateClient().GetAsync("/api/insights/today?vendor=f5");
        response.EnsureSuccessStatusCode();
        AssertClean(await response.Content.ReadFromJsonAsync<JsonElement>(), "today's lesson");
    }

    private static void AssertClean(JsonElement json, string what)
    {
        var text = json.ToString();
        foreach (var field in Internal)
            Assert.False(text.Contains($"\"{field}\"", StringComparison.OrdinalIgnoreCase),
                $"{what} leaked the internal field \"{field}\".");

        Assert.DoesNotContain("INTERNAL", text, StringComparison.Ordinal);
    }
}
