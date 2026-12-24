using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TheRoundRobin.Api.Tests;

/// <summary>
/// Starts the real API in memory and calls each address, against the real Atlas database.
/// The connection string is NOT in this project. The tests use the one stored in
/// Manage User Secrets on the TheRoundRobin.Api project, so there is a single copy and it is never pushed.
/// The sample data must be loaded first (database/seed.js).
/// </summary>
public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiTests(WebApplicationFactory<Program> factory) => _client = factory.CreateClient();

    private async Task<JsonElement> GetJson(string path)
    {
        var response = await _client.GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path} returned {(int)response.StatusCode}: {text}");
        Assert.False(string.IsNullOrWhiteSpace(text), $"GET {path} returned an empty body");
        return JsonDocument.Parse(text).RootElement;
    }

    // ---- the database is reachable ----

    [Fact]
    public async Task Health_reports_the_database_connected()
    {
        var json = await GetJson("/api/health");
        Assert.Equal("connected", json.GetProperty("database").GetString());
    }

    // ---- every address always produces something ----

    [Theory]
    [InlineData("/api/vendors")]
    [InlineData("/api/insights")]
    [InlineData("/api/insights?vendor=f5")]
    [InlineData("/api/alerts")]
    [InlineData("/api/alerts?type=security")]
    [InlineData("/api/alerts?type=news")]
    public async Task List_addresses_return_at_least_one_item(string path)
    {
        var json = await GetJson(path);
        Assert.Equal(JsonValueKind.Array, json.ValueKind);
        Assert.True(json.GetArrayLength() > 0, $"GET {path} returned an empty list");
    }

    [Theory]
    [InlineData("/api/insights/today?vendor=f5")]
    [InlineData("/api/insights/f5-oneconnect")]
    [InlineData("/api/insights/f5-vs-precedence")]
    [InlineData("/api/alerts/sample-a1")]
    public async Task Single_item_addresses_return_a_document_with_a_slug_and_title(string path)
    {
        var json = await GetJson(path);
        Assert.Equal(JsonValueKind.Object, json.ValueKind);
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("slug").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("title").GetString()));
    }

    // ---- the content itself: paragraphs and diagram ----

    [Fact]
    public async Task Vendors_are_the_six_on_offer_and_each_has_a_name()
    {
        var json = await GetJson("/api/vendors");
        Assert.Equal(6, json.GetArrayLength());
        foreach (var vendor in json.EnumerateArray())
        {
            Assert.False(string.IsNullOrWhiteSpace(vendor.GetProperty("slug").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(vendor.GetProperty("name").GetString()));
        }
    }

    [Fact]
    public async Task OneConnect_carries_its_paragraphs_and_its_diagram_script()
    {
        var json = await GetJson("/api/insights/f5-oneconnect");
        Assert.Equal("connection-flow", json.GetProperty("template").GetString());
        Assert.True(json.GetProperty("body").GetArrayLength() > 0, "no paragraphs");
        var content = json.GetProperty("content");
        Assert.Equal(3, content.GetProperty("clients").GetArrayLength());
        Assert.True(content.GetProperty("packets").GetArrayLength() > 0, "no packets in the diagram script");
        Assert.True(json.GetProperty("durationSeconds").GetDouble() > 0);
    }

    [Fact]
    public async Task Precedence_uses_the_worked_table_template_and_has_paragraphs()
    {
        var json = await GetJson("/api/insights/f5-vs-precedence");
        Assert.Equal("worked-table", json.GetProperty("template").GetString());
        Assert.True(json.GetProperty("body").GetArrayLength() > 0, "no paragraphs");
        Assert.Equal(JsonValueKind.Object, json.GetProperty("content").ValueKind);
    }

    [Fact]
    public async Task The_insight_list_leaves_out_the_heavy_parts()
    {
        var json = await GetJson("/api/insights?vendor=f5");
        foreach (var insight in json.EnumerateArray())
        {
            Assert.False(insight.TryGetProperty("content", out _), "the list should not carry diagram content");
            Assert.False(insight.TryGetProperty("body", out _), "the list should not carry paragraphs");
            Assert.Equal("f5", insight.GetProperty("vendor").GetString());
        }
    }

    [Fact]
    public async Task The_alert_list_says_which_alerts_have_a_detail_page()
    {
        var json = await GetJson("/api/alerts");
        Assert.Contains(json.EnumerateArray(), a => a.GetProperty("hasDetail").GetBoolean());
        Assert.All(json.EnumerateArray(), a => Assert.False(a.TryGetProperty("detail", out _)));
    }

    // ---- wrong requests get a clear answer, not a crash ----

    [Fact]
    public async Task Today_without_a_vendor_is_a_bad_request()
    {
        var response = await _client.GetAsync("/api/insights/today");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/insights/does-not-exist")]
    [InlineData("/api/insights/today?vendor=does-not-exist")]
    [InlineData("/api/alerts/does-not-exist")]
    public async Task Unknown_items_are_not_found(string path)
    {
        var response = await _client.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
