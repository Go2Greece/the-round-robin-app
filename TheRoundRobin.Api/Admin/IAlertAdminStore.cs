namespace TheRoundRobin.Api.Admin;

public interface IAlertAdminStore
{
    Task<AlertPage> ListAsync(AlertQuery query, CancellationToken ct);
    Task<AlertResponse?> GetAsync(string id, CancellationToken ct);
    Task<AlertWriteResult> CreateAsync(AlertRequest input, CancellationToken ct);
    Task<AlertWriteResult> UpdateAsync(string id, AlertRequest input, CancellationToken ct);

    /// <summary>Only a draft can be removed. A published alert must be withdrawn instead.</summary>
    Task<AlertWriteResult> DeleteAsync(string id, CancellationToken ct);

    Task EnsureIndexesAsync(CancellationToken ct);
}
