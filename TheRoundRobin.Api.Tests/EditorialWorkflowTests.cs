using TheRoundRobin.Api.Admin;
using Xunit;

namespace TheRoundRobin.Api.Tests;

/// <summary>
/// The rules that decide who can move a lesson where. These are pure, so they are cheap to assert
/// exhaustively, and they are the thing standing between a content generator and a published
/// lesson.
/// </summary>
public class EditorialWorkflowTests
{
    [Fact]
    public void A_generator_can_never_approve_schedule_publish_or_withdraw()
    {
        LessonStatus[] forbidden =
            [LessonStatus.Approved, LessonStatus.Scheduled, LessonStatus.Published, LessonStatus.Withdrawn];

        // from == to is a no-op and is allowed everywhere, so it is not a route into a status.
        foreach (var from in LessonStatuses.All)
            foreach (var to in forbidden.Where(t => t != from))
                Assert.False(LessonWorkflow.CanMove(from, to, Actor.Generator),
                    $"A generator must not be able to move {from} to {to}.");
    }

    [Fact]
    public void A_generator_can_only_claim_submit_and_fail()
    {
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Pending, LessonStatus.Generating, Actor.Generator));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Generating, LessonStatus.AwaitingReview, Actor.Generator));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Generating, LessonStatus.Failed, Actor.Generator));

        // Everything else it might try.
        Assert.False(LessonWorkflow.CanMove(LessonStatus.Draft, LessonStatus.Generating, Actor.Generator));
        Assert.False(LessonWorkflow.CanMove(LessonStatus.AwaitingReview, LessonStatus.Approved, Actor.Generator));
        Assert.False(LessonWorkflow.CanMove(LessonStatus.ChangesRequested, LessonStatus.Generating, Actor.Generator));
    }

    [Fact]
    public void A_lesson_cannot_reach_subscribers_without_being_generated_and_reviewed()
    {
        // No one-step route from Draft to anything live.
        Assert.False(LessonWorkflow.CanMove(LessonStatus.Draft, LessonStatus.Published, Actor.Administrator));
        Assert.False(LessonWorkflow.CanMove(LessonStatus.Draft, LessonStatus.Approved, Actor.Administrator));
        Assert.False(LessonWorkflow.CanMove(LessonStatus.Draft, LessonStatus.Scheduled, Actor.Administrator));
        Assert.False(LessonWorkflow.CanMove(LessonStatus.Pending, LessonStatus.Published, Actor.Administrator));
        Assert.False(LessonWorkflow.CanMove(LessonStatus.Generating, LessonStatus.Published, Actor.Administrator));
    }

    [Fact]
    public void The_intended_route_works_end_to_end()
    {
        var a = Actor.Administrator;
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Draft, LessonStatus.Pending, a));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Pending, LessonStatus.Generating, Actor.Generator));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Generating, LessonStatus.AwaitingReview, Actor.Generator));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.AwaitingReview, LessonStatus.Approved, a));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Approved, LessonStatus.Scheduled, a));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Approved, LessonStatus.Published, a));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Scheduled, LessonStatus.Published, a));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Published, LessonStatus.Withdrawn, a));

        // And the correction loop.
        Assert.True(LessonWorkflow.CanMove(LessonStatus.AwaitingReview, LessonStatus.ChangesRequested, a));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.ChangesRequested, LessonStatus.Pending, a));
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Failed, LessonStatus.Pending, a));
    }

    [Fact]
    public void Only_a_draft_can_be_deleted()
    {
        Assert.True(LessonStatuses.CanDelete(LessonStatus.Draft));
        foreach (var s in LessonStatuses.All.Where(x => x != LessonStatus.Draft))
            Assert.False(LessonStatuses.CanDelete(s), $"{s} must not be deletable.");
    }

    [Fact]
    public void Only_published_is_visible_to_subscribers()
    {
        Assert.True(LessonStatuses.IsPublic(LessonStatus.Published));
        foreach (var s in LessonStatuses.All.Where(x => x != LessonStatus.Published))
            Assert.False(LessonStatuses.IsPublic(s), $"{s} must not be public.");
    }

    [Theory]
    [InlineData(LessonStatus.Draft, "draft")]
    [InlineData(LessonStatus.AwaitingReview, "awaitingReview")]
    [InlineData(LessonStatus.ChangesRequested, "changesRequested")]
    [InlineData(LessonStatus.Published, "published")]
    public void Statuses_store_as_lower_camel_case(LessonStatus value, string stored)
    {
        Assert.Equal(stored, LessonStatuses.Store(value));
        Assert.Equal(value, LessonStatuses.Read(stored));
    }

    [Fact]
    public void An_unknown_or_missing_status_reads_as_draft_never_as_published()
    {
        Assert.Equal(LessonStatus.Draft, LessonStatuses.ReadOrDraft(null));
        Assert.Equal(LessonStatus.Draft, LessonStatuses.ReadOrDraft(""));
        Assert.Equal(LessonStatus.Draft, LessonStatuses.ReadOrDraft("something-else"));
    }

    [Theory]
    [InlineData(80, "80 sec")]
    [InlineData(45, "45 sec")]
    [InlineData(null, null)]
    [InlineData(0, null)]
    public void The_duration_label_is_derived_not_typed(int? seconds, string? label) =>
        Assert.Equal(label, InsightDuration.Label(seconds));

    [Fact]
    public void A_refusal_says_what_would_have_been_allowed()
    {
        var message = LessonWorkflow.Explain(LessonStatus.Draft, LessonStatus.Published, Actor.Administrator);
        Assert.Contains("Draft", message);
        Assert.Contains("Published", message);
        Assert.Contains("Pending", message);
    }

    [Fact]
    public void A_generator_may_write_a_brief_and_queue_it_but_go_no_further()
    {
        // The one authoring move it gained, so creating lessons from nothing is possible.
        Assert.True(LessonWorkflow.CanMove(LessonStatus.Draft, LessonStatus.Pending, Actor.Generator));

        // And nothing beyond it. A brief it wrote itself is still reviewed by a person.
        LessonStatus[] beyond =
            [LessonStatus.Approved, LessonStatus.Scheduled, LessonStatus.Published, LessonStatus.Withdrawn];

        foreach (var to in beyond)
        {
            Assert.False(LessonWorkflow.CanMove(LessonStatus.Draft, to, Actor.Generator),
                $"A generator must not move its own draft to {to}.");
            Assert.False(LessonWorkflow.CanMove(LessonStatus.AwaitingReview, to, Actor.Generator),
                $"A generator must not move a reviewed lesson to {to}.");
        }
    }
}
