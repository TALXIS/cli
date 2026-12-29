using TALXIS.CLI.Core.Contracts.Dataverse;
using TALXIS.CLI.Platform.Dataverse.Application.Sdk;
using TALXIS.CLI.Platform.Dataverse.Runtime;

namespace TALXIS.CLI.Platform.Dataverse.Application.Services;

internal sealed class DataverseEnvironmentThemeService : IEnvironmentThemeService
{
    public async Task<ThemeSetResult> SetAsync(string? profileName, ThemeSetOptions options, CancellationToken ct)
    {
        using var conn = await DataverseCommandBridge.ConnectAsync(profileName, ct).ConfigureAwait(false);
        return await ThemeManager.SetAsync(conn.Client, options, ct).ConfigureAwait(false);
    }

    public async Task<ThemeInfo> GetAsync(string? profileName, CancellationToken ct)
    {
        using var conn = await DataverseCommandBridge.ConnectAsync(profileName, ct).ConfigureAwait(false);
        return await ThemeManager.GetAsync(conn.Client, ct).ConfigureAwait(false);
    }

    public async Task<string?> ResetAsync(string? profileName, CancellationToken ct)
    {
        using var conn = await DataverseCommandBridge.ConnectAsync(profileName, ct).ConfigureAwait(false);
        return await ThemeManager.ResetAsync(conn.Client, ct).ConfigureAwait(false);
    }
}
