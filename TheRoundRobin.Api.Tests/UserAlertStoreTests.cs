using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using TheRoundRobin.Api.Alerts;
using Xunit;

namespace TheRoundRobin.Api.Tests;

/// <summary>
/// rr_user_alerts against the real store. Each test uses a userId of its own, so it writes only
/// its own documents and never touches anyone else's.
/// </summary>
public class UserAlertStoreTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private IUserAlertStore Store =>
        factory.Services.CreateScope().ServiceProvider.GetRequiredService<IUserAlertStore>();

    private static (ObjectId user, ObjectId alert) Fresh() =>
        (ObjectId.GenerateNewId(), ObjectId.GenerateNewId());

    [Fact]
    public async Task The_first_interaction_creates_the_document()
    {
        var (user, alert) = Fresh();
        var before = await Store.ForUserAsync(user, default);
        Assert.Empty(before);

        var saved = await Store.ApplyAsync(user, alert, UserAlertAction.MarkRead, default);

        Assert.Equal(user, saved.UserId);
        Assert.Equal(alert, saved.AlertId);
        Assert.NotNull(saved.ReadAt);
        Assert.Single(await Store.ForUserAsync(user, default));
    }

    [Fact]
    public async Task Nothing_exists_until_the_user_acts()
    {
        var (user, _) = Fresh();
        // No interaction has happened, so there is no document: an eligible alert is simply unread.
        Assert.Empty(await Store.ForUserAsync(user, default));
    }

    [Fact]
    public async Task One_action_never_resets_another()
    {
        var (user, alert) = Fresh();

        await Store.ApplyAsync(user, alert, UserAlertAction.Save, default);
        await Store.ApplyAsync(user, alert, UserAlertAction.Like, default);
        await Store.ApplyAsync(user, alert, UserAlertAction.MarkRead, default);
        var afterArchive = await Store.ApplyAsync(user, alert, UserAlertAction.Archive, default);

        Assert.NotNull(afterArchive.SavedAt);
        Assert.NotNull(afterArchive.LikedAt);
        Assert.NotNull(afterArchive.ReadAt);
        Assert.NotNull(afterArchive.ArchivedAt);

        // Marking it unread must clear only readAt.
        var afterUnread = await Store.ApplyAsync(user, alert, UserAlertAction.MarkUnread, default);

        Assert.Null(afterUnread.ReadAt);
        Assert.NotNull(afterUnread.SavedAt);
        Assert.NotNull(afterUnread.LikedAt);
        Assert.NotNull(afterUnread.ArchivedAt);
    }

    [Theory]
    [InlineData(UserAlertAction.Save, UserAlertAction.Unsave)]
    [InlineData(UserAlertAction.Like, UserAlertAction.Unlike)]
    [InlineData(UserAlertAction.Archive, UserAlertAction.Restore)]
    [InlineData(UserAlertAction.MarkRead, UserAlertAction.MarkUnread)]
    public async Task Every_action_can_be_undone(UserAlertAction doIt, UserAlertAction undoIt)
    {
        var (user, alert) = Fresh();

        var on = await Store.ApplyAsync(user, alert, doIt, default);
        Assert.True(Stamp(on, doIt) is not null, $"{doIt} did not set its timestamp");

        var off = await Store.ApplyAsync(user, alert, undoIt, default);
        Assert.True(Stamp(off, doIt) is null, $"{undoIt} did not clear {doIt}");
    }

    [Fact]
    public async Task Repeating_an_action_keeps_one_document()
    {
        var (user, alert) = Fresh();

        for (var i = 0; i < 4; i++)
            await Store.ApplyAsync(user, alert, UserAlertAction.MarkRead, default);

        // The unique index on userId and alertId makes a second document impossible.
        Assert.Single(await Store.ForUserAsync(user, default));
    }

    [Fact]
    public async Task Two_users_keep_separate_records()
    {
        var alert = ObjectId.GenerateNewId();
        var one = ObjectId.GenerateNewId();
        var two = ObjectId.GenerateNewId();

        await Store.ApplyAsync(one, alert, UserAlertAction.Save, default);
        await Store.ApplyAsync(two, alert, UserAlertAction.Dismiss, default);

        var first = (await Store.ForUserAsync(one, default))[alert];
        var second = (await Store.ForUserAsync(two, default))[alert];

        Assert.NotNull(first.SavedAt);
        Assert.Null(first.DismissedAt);
        Assert.NotNull(second.DismissedAt);
        Assert.Null(second.SavedAt);
    }

    private static DateTime? Stamp(UserAlertDocument doc, UserAlertAction action) => action switch
    {
        UserAlertAction.MarkRead => doc.ReadAt,
        UserAlertAction.Archive => doc.ArchivedAt,
        UserAlertAction.Save => doc.SavedAt,
        UserAlertAction.Like => doc.LikedAt,
        UserAlertAction.Dismiss => doc.DismissedAt,
        _ => null
    };
}
