namespace TheRoundRobin.Api.Admin;

public interface ISettingsStore
{
    Task<AdministrationSettings> GetAsync(CancellationToken ct);
    Task<AdministrationSettings> SaveAsync(AdministrationSettingsRequest input, CancellationToken ct);
}
