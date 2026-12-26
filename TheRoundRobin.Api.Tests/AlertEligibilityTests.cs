using MongoDB.Bson;
using TheRoundRobin.Api.Admin;
using TheRoundRobin.Api.Alerts;
using Xunit;

namespace TheRoundRobin.Api.Tests;

/// <summary>
/// The audience rules, with no database in the way. These decide what a subscriber sees, so each
/// rule in the brief gets its own test.
/// </summary>
public class AlertEligibilityTests
{
    private static readonly DateTime Now = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private static AlertResponse Alert(
        AlertStatus status = AlertStatus.Published,
        bool allVendors = false,
        string[]? vendors = null,
        DateTime? publishedAt = null,
        DateTime? expiresAt = null,
        string? id = null) => new()
        {
            Id = id ?? ObjectId.GenerateNewId().ToString(),
            Title = "An alert",
            Status = status,
            AllVendors = allVendors,
            Vendors = [.. vendors ?? []],
            PublishedAt = publishedAt ?? Now.AddDays(-1),
            ExpiresAt = expiresAt
        };

    // ---- what is live -------------------------------------------------------------

    [Theory]
    [InlineData(AlertStatus.Draft)]
    [InlineData(AlertStatus.Scheduled)]
    [InlineData(AlertStatus.Withdrawn)]
    public void Only_published_alerts_are_live(AlertStatus status) =>
        Assert.False(AlertEligibility.IsLive(Alert(status: status, allVendors: true), Now));

    [Fact]
    public void A_published_alert_in_the_past_is_live() =>
        Assert.True(AlertEligibility.IsLive(Alert(allVendors: true), Now));

    [Fact]
    public void A_publication_time_in_the_future_is_not_live_yet() =>
        Assert.False(AlertEligibility.IsLive(Alert(allVendors: true, publishedAt: Now.AddHours(1)), Now));

    [Fact]
    public void An_alert_past_its_expiry_is_not_live() =>
        Assert.False(AlertEligibility.IsLive(Alert(allVendors: true, expiresAt: Now.AddMinutes(-1)), Now));

    [Fact]
    public void An_alert_before_its_expiry_is_live() =>
        Assert.True(AlertEligibility.IsLive(Alert(allVendors: true, expiresAt: Now.AddMinutes(1)), Now));

    [Fact]
    public void No_expiry_means_it_stays_live() =>
        Assert.True(AlertEligibility.IsLive(Alert(allVendors: true, expiresAt: null), Now));

    // ---- who it reaches -----------------------------------------------------------

    [Fact]
    public void A_global_alert_reaches_a_subscriber_with_no_vendors_at_all() =>
        Assert.True(AlertEligibility.Targets(Alert(allVendors: true), []));

    [Fact]
    public void A_targeted_alert_reaches_a_subscriber_sharing_one_vendor() =>
        Assert.True(AlertEligibility.Targets(Alert(vendors: ["f5", "netscaler"]), ["netscaler", "aws"]));

    [Fact]
    public void A_targeted_alert_misses_a_subscriber_sharing_none() =>
        Assert.False(AlertEligibility.Targets(Alert(vendors: ["f5"]), ["aws", "azure"]));

    [Fact]
    public void Vendor_matching_ignores_case() =>
        Assert.True(AlertEligibility.Targets(Alert(vendors: ["f5"]), ["F5"]));

    [Fact]
    public void A_multi_vendor_alert_appears_once_however_many_vendors_match()
    {
        var alert = Alert(vendors: ["f5", "netscaler", "imperva"]);
        var feed = AlertEligibility.ForUser([alert], ["f5", "netscaler", "imperva"], NoInteractions, Now);
        Assert.Single(feed);
    }

    [Fact]
    public void Adding_a_vendor_opens_up_that_vendors_existing_alerts()
    {
        var alert = Alert(vendors: ["imperva"], publishedAt: Now.AddDays(-30));

        Assert.Empty(AlertEligibility.ForUser([alert], ["f5"], NoInteractions, Now));
        // The same alert, the same moment: only the subscriber's vendor list changed.
        Assert.Single(AlertEligibility.ForUser([alert], ["f5", "imperva"], NoInteractions, Now));
    }

    // ---- the feeds ----------------------------------------------------------------

    private static readonly Dictionary<ObjectId, UserAlertDocument> NoInteractions = [];

    private static Dictionary<ObjectId, UserAlertDocument> With(string alertId, Action<UserAlertDocument> set)
    {
        var oid = ObjectId.Parse(alertId);
        var doc = new UserAlertDocument { AlertId = oid, UserId = ObjectId.GenerateNewId() };
        set(doc);
        return new Dictionary<ObjectId, UserAlertDocument> { [oid] = doc };
    }

    [Fact]
    public void An_alert_with_no_interaction_is_in_the_active_feed()
    {
        var feed = AlertEligibility.ForUser([Alert(allVendors: true)], [], NoInteractions, Now);
        Assert.Equal(AlertFeed.Active, feed.Single().Feed);
        Assert.Null(feed.Single().Interaction);
    }

    [Fact]
    public void An_archived_alert_leaves_the_active_feed_but_stays_in_the_archive()
    {
        var id = ObjectId.GenerateNewId().ToString();
        var feed = AlertEligibility.ForUser(
            [Alert(allVendors: true, id: id)], [], With(id, d => d.ArchivedAt = Now), Now);

        Assert.Equal(AlertFeed.Archive, feed.Single().Feed);
    }

    [Fact]
    public void A_dismissed_alert_is_in_neither_feed()
    {
        var id = ObjectId.GenerateNewId().ToString();
        var feed = AlertEligibility.ForUser(
            [Alert(allVendors: true, id: id)], [], With(id, d => d.DismissedAt = Now), Now);

        Assert.Empty(feed);
    }

    [Fact]
    public void An_archived_alert_that_expires_leaves_the_archive_too()
    {
        var id = ObjectId.GenerateNewId().ToString();
        var expired = Alert(allVendors: true, expiresAt: Now.AddMinutes(-1), id: id);

        Assert.Empty(AlertEligibility.ForUser([expired], [], With(id, d => d.ArchivedAt = Now), Now));
    }

    [Fact]
    public void Reading_an_alert_leaves_it_in_the_active_feed()
    {
        var id = ObjectId.GenerateNewId().ToString();
        var feed = AlertEligibility.ForUser(
            [Alert(allVendors: true, id: id)], [], With(id, d => d.ReadAt = Now), Now);

        Assert.Equal(AlertFeed.Active, feed.Single().Feed);
        Assert.NotNull(feed.Single().Interaction!.ReadAt);
    }

    [Fact]
    public void The_feed_is_newest_first()
    {
        var old = Alert(allVendors: true, publishedAt: Now.AddDays(-9));
        var recent = Alert(allVendors: true, publishedAt: Now.AddDays(-1));
        var middle = Alert(allVendors: true, publishedAt: Now.AddDays(-4));

        var feed = AlertEligibility.ForUser([old, recent, middle], [], NoInteractions, Now);

        Assert.Equal([recent.Id, middle.Id, old.Id], feed.Select(x => x.Alert.Id));
    }

    [Fact]
    public void Drafts_and_withdrawn_alerts_never_reach_a_subscriber()
    {
        var feed = AlertEligibility.ForUser(
        [
            Alert(AlertStatus.Draft, allVendors: true),
            Alert(AlertStatus.Scheduled, allVendors: true, publishedAt: Now.AddDays(1)),
            Alert(AlertStatus.Withdrawn, allVendors: true),
            Alert(AlertStatus.Published, allVendors: true)
        ], [], NoInteractions, Now);

        Assert.Single(feed);
        Assert.Equal(AlertStatus.Published, feed.Single().Alert.Status);
    }
}

/// <summary>
/// The casing that reaches the app. The app writes severity straight into a class attribute and
/// compares type to the literal "security", so neither may drift.
/// </summary>
public class AlertValueTests
{
    [Theory]
    [InlineData(AlertSeverity.Critical, "CRITICAL")]
    [InlineData(AlertSeverity.High, "HIGH")]
    [InlineData(AlertSeverity.Informational, "INFORMATIONAL")]
    public void Severity_is_stored_upper_case(AlertSeverity value, string stored) =>
        Assert.Equal(stored, AlertValues.Store(value));

    [Theory]
    [InlineData(AlertType.Security, "security")]
    [InlineData(AlertType.News, "news")]
    public void Type_is_stored_lower_case(AlertType value, string stored) =>
        Assert.Equal(stored, AlertValues.Store(value));

    [Fact]
    public void Status_is_stored_lower_case() =>
        Assert.Equal("published", AlertValues.Store(AlertStatus.Published));

    [Fact]
    public void A_document_with_no_status_reads_as_published() =>
        Assert.Equal(AlertStatus.Published, AlertValues.ReadStatus(null));

    [Fact]
    public void The_app_has_no_styling_for_low_or_informational()
    {
        Assert.False(AlertValues.AppHasStyleFor(AlertSeverity.Low));
        Assert.False(AlertValues.AppHasStyleFor(AlertSeverity.Informational));
        Assert.True(AlertValues.AppHasStyleFor(AlertSeverity.Critical));
    }
}
