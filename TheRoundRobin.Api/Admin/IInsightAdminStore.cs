namespace TheRoundRobin.Api.Admin;

public interface IInsightAdminStore
{
    Task EnsureIndexesAsync(CancellationToken ct);

    /// <summary>A page of lessons and the counts over the whole matching set, in one round trip.</summary>
    Task<InsightPage> ListAsync(InsightQuery query, CancellationToken ct);

    Task<InsightDetail?> GetAsync(string id, CancellationToken ct);

    Task<InsightWriteResult> CreateAsync(InsightRequest request, CancellationToken ct);
    Task<InsightWriteResult> UpdateAsync(string id, InsightRequest request, CancellationToken ct);
    Task<InsightWriteResult> DeleteAsync(string id, CancellationToken ct);
    Task<InsightWriteResult> DuplicateAsync(string id, CancellationToken ct);

    /// <summary>
    /// Any administrator-driven move: submit, approve, request changes, schedule, publish,
    /// withdraw, retry. The state machine decides whether it is allowed.
    /// </summary>
    /// <summary>
    /// Moves a lesson, as <paramref name="actor"/>. The actor decides which moves are legal, so a
    /// generation credential cannot reach a status an administrator alone may set.
    /// </summary>
    Task<InsightWriteResult> MoveAsync(string id, LessonStatus to, InsightActionRequest request,
        CancellationToken ct, Actor actor = Actor.Administrator);

    // ---- the content-generation surface ------------------------------------------------
    Task<List<GenerationBrief>> QueueAsync(LessonStatus status, int limit, CancellationToken ct);
    Task<GenerationBrief?> BriefAsync(string id, CancellationToken ct);

    /// <summary>
    /// Takes a Pending lesson for generation. Atomic: the update matches on the status still being
    /// Pending, so of two generators racing for the same lesson exactly one wins and the other is
    /// told the claim was lost.
    /// </summary>
    Task<InsightWriteResult> ClaimAsync(string id, ClaimRequest request, CancellationToken ct);

    Task<InsightWriteResult> SubmitAsync(string id, GenerationSubmission submission, CancellationToken ct);
    Task<InsightWriteResult> ReportFailureAsync(string id, FailureReport report, CancellationToken ct);

    /// <summary>
    /// Puts lessons whose claim lapsed back in the queue. Safe to call repeatedly: it only touches
    /// documents still Generating whose claimExpiresAt is in the past.
    /// </summary>
    Task<int> RecoverAbandonedAsync(CancellationToken ct);
}
