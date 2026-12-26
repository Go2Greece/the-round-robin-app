namespace TheRoundRobin.Api.Admin;

public interface IInsightAdminStore
{
    /// <summary>A page of lessons and the counts over the whole matching set, in one round trip.</summary>
    Task<InsightPage> ListAsync(InsightQuery query, CancellationToken ct);
}
