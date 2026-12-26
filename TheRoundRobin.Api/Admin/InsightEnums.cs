namespace TheRoundRobin.Api.Admin;

/// <summary>
/// Where a lesson is in the editorial workflow.
/// <para>
/// Stored lower camelCase, which is what the two values already in the database use
/// ("published", "draft"). database/CONTENT.md's rule still holds for the mobile app: only
/// "published" is ever shown, everything else is hidden.
/// </para>
/// </summary>
public enum LessonStatus
{
    /// <summary>Being written by an administrator. The only status that can be deleted.</summary>
    Draft,

    /// <summary>Submitted for generation and waiting for a generator to claim it.</summary>
    Pending,

    /// <summary>Claimed by a generator and being worked on. Claiming is atomic.</summary>
    Generating,

    /// <summary>Generated content has been submitted and needs an administrator to look at it.</summary>
    AwaitingReview,

    /// <summary>An administrator asked for corrections. Goes back round for generation.</summary>
    ChangesRequested,

    /// <summary>Signed off. Can now be scheduled or published.</summary>
    Approved,

    /// <summary>Approved with a publication date in the future.</summary>
    Scheduled,

    /// <summary>Live. The only status the mobile app shows.</summary>
    Published,

    /// <summary>Generation failed; generationError says why.</summary>
    Failed,

    /// <summary>Taken down after being published.</summary>
    Withdrawn
}

/// <summary>Who is asking for a status change. The two have very different powers.</summary>
public enum Actor
{
    /// <summary>A signed-in administrator, through the administration site.</summary>
    Administrator,

    /// <summary>
    /// A content generator holding the ContentGeneration key. It may claim work, hand back
    /// generated content and report a failure. It may never approve, schedule or publish.
    /// </summary>
    Generator
}

public static class LessonStatuses
{
    public static readonly LessonStatus[] All = Enum.GetValues<LessonStatus>();

    /// <summary>Stored lower camelCase: draft, awaitingReview, changesRequested, and so on.</summary>
    public static string Store(LessonStatus value)
    {
        var name = value.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    public static LessonStatus? Read(string? stored) =>
        Enum.TryParse<LessonStatus>(stored?.Trim().Replace("-", "").Replace("_", ""),
            ignoreCase: true, out var value) ? value : null;

    /// <summary>A document with no status, or one nobody recognises, is treated as a draft.</summary>
    public static LessonStatus ReadOrDraft(string? stored) => Read(stored) ?? LessonStatus.Draft;

    /// <summary>"Awaiting Review", for a screen.</summary>
    public static string Label(LessonStatus value) =>
        System.Text.RegularExpressions.Regex.Replace(value.ToString(), "([a-z])([A-Z])", "$1 $2");

    /// <summary>Only a draft can be destroyed. Anything else is withdrawn or sent back.</summary>
    public static bool CanDelete(LessonStatus value) => value is LessonStatus.Draft;

    /// <summary>The statuses a generator is allowed to pick work up from.</summary>
    public static bool IsClaimable(LessonStatus value) => value is LessonStatus.Pending;

    /// <summary>
    /// Live to subscribers. Deliberately only Published, matching what the mobile store already
    /// filters on, so no new status can accidentally become visible in the app.
    /// </summary>
    public static bool IsPublic(LessonStatus value) => value is LessonStatus.Published;
}

/// <summary>
/// The editorial state machine, in one place so the API, the MCP surface and the administration
/// site cannot disagree about what is allowed.
/// </summary>
public static class LessonWorkflow
{
    /// <summary>
    /// What an administrator may do. Note what is absent: nothing moves straight from Draft to
    /// Published, so a lesson cannot reach subscribers without having been generated and reviewed.
    /// </summary>
    private static readonly Dictionary<LessonStatus, LessonStatus[]> ByAdministrator = new()
    {
        [LessonStatus.Draft] = [LessonStatus.Pending],
        [LessonStatus.Pending] = [LessonStatus.Draft],
        // An administrator can pull a stuck job back; the generator itself cannot.
        [LessonStatus.Generating] = [LessonStatus.Pending, LessonStatus.Failed, LessonStatus.Draft],
        [LessonStatus.AwaitingReview] = [LessonStatus.Approved, LessonStatus.ChangesRequested],
        [LessonStatus.ChangesRequested] = [LessonStatus.Pending, LessonStatus.Draft],
        [LessonStatus.Approved] = [LessonStatus.Scheduled, LessonStatus.Published, LessonStatus.ChangesRequested],
        [LessonStatus.Scheduled] = [LessonStatus.Published, LessonStatus.Approved, LessonStatus.Withdrawn],
        [LessonStatus.Published] = [LessonStatus.Withdrawn],
        [LessonStatus.Failed] = [LessonStatus.Pending, LessonStatus.Draft],
        [LessonStatus.Withdrawn] = [LessonStatus.Approved, LessonStatus.Draft]
    };

    /// <summary>
    /// What a generator may do, and it is a very short list. It can take work from the queue, hand
    /// back what it produced, and admit that it failed. Approving, scheduling and publishing are
    /// absent by design: holding the ContentGeneration key must never be enough to reach
    /// subscribers.
    /// </summary>
    /// <summary>
    /// Everything a generation credential may do, and it is a short list by design.
    /// <para>
    /// Draft to Pending is here because a generator may now write its own brief and put it in the
    /// queue. That is upstream of review and reaches nobody: the lesson still has to be claimed,
    /// generated, reviewed by a person and approved by a person before a subscriber sees it. The
    /// line that matters is unmoved, and there is still no entry from which a generator reaches
    /// Approved, Scheduled, Published or Withdrawn.
    /// </para>
    /// </summary>
    private static readonly Dictionary<LessonStatus, LessonStatus[]> ByGenerator = new()
    {
        [LessonStatus.Draft] = [LessonStatus.Pending],
        [LessonStatus.Pending] = [LessonStatus.Generating],
        [LessonStatus.Generating] = [LessonStatus.AwaitingReview, LessonStatus.Failed]
    };

    public static LessonStatus[] Allowed(LessonStatus from, Actor actor) =>
        (actor is Actor.Generator ? ByGenerator : ByAdministrator).TryGetValue(from, out var to) ? to : [];

    public static bool CanMove(LessonStatus from, LessonStatus to, Actor actor) =>
        from == to || Array.IndexOf(Allowed(from, actor), to) >= 0;

    /// <summary>A sentence for a 409, naming what would have been allowed.</summary>
    public static string Explain(LessonStatus from, LessonStatus to, Actor actor)
    {
        var allowed = Allowed(from, actor);
        var who = actor is Actor.Generator ? "A generator" : "An administrator";
        var tail = allowed.Length == 0
            ? $"nothing can move out of {LessonStatuses.Label(from)}"
            : "only " + string.Join(", ", allowed.Select(LessonStatuses.Label)) + " is possible";
        return $"{who} cannot move a lesson from {LessonStatuses.Label(from)} to " +
               $"{LessonStatuses.Label(to)}: {tail}.";
    }
}
