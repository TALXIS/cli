using Microsoft.Identity.Client;
using TALXIS.CLI.Core.Contracts.Dataverse;
using TALXIS.CLI.Platform.Dataverse.Application.Sdk;
using TALXIS.CLI.Platform.Dataverse.Runtime;
using TALXIS.CLI.Platform.Xrm;

namespace TALXIS.CLI.Platform.Dataverse.Application.Services;

internal sealed class DataversePackageImportService : IPackageImportService
{
    private readonly PackageSettingsService _settings;

    public DataversePackageImportService(PackageSettingsService settings)
        => _settings = settings ?? throw new ArgumentNullException(nameof(settings));

    public async Task<PackageImportResult> ImportAsync(PackageImportRequest request, CancellationToken ct)
    {
        try
        {
            // First, because it needs no sign-in: a mistake in the settings shows right away.
            var plan = _settings.Load(request);

            try
            {
                await DataverseCommandBridge.PrimeTokenAsync(request.ProfileName, ct).ConfigureAwait(false);
            }
            catch (MsalUiRequiredException)
            {
                return new PackageImportResult(
                    Succeeded: false,
                    ErrorMessage: null,
                    LogFilePath: null,
                    CmtLogFilePath: null,
                    InteractiveAuthRequired: true);
            }

            IReadOnlyList<BoundPackageReference> bound = [];
            var runtimeSettings = request.Settings;
            if (plan is not null)
            {
                bound = await _settings.EnsureConnectionsAsync(request.ProfileName, plan, ct).ConfigureAwait(false);
                runtimeSettings = PackageSettingsPlanner.AddToRuntimeSettings(request.Settings, plan, bound);
            }

            var deploy = await LegacyAssemblyHostSubprocess.RunPackageDeployerAsync(new PackageDeployerRequest(
                request.PackagePath,
                ProfileId: request.ProfileName ?? string.Empty,
                ConfigDirectory: null,
                runtimeSettings,
                request.LogFile,
                request.LogConsole,
                request.Verbose,
                TemporaryArtifactsDirectory: string.Empty,
                ParentProcessId: System.Environment.ProcessId,
                NuGetPackageName: request.NuGetPackageName,
                NuGetPackageVersion: request.NuGetPackageVersion)).ConfigureAwait(false);

            if (deploy.Succeeded && plan is not null)
                await _settings.AssignRemainingAsync(request.ProfileName, plan, bound, ct).ConfigureAwait(false);

            return new PackageImportResult(
                Succeeded: deploy.Succeeded,
                ErrorMessage: deploy.ErrorMessage,
                LogFilePath: deploy.LogFilePath,
                CmtLogFilePath: deploy.CmtLogFilePath,
                InteractiveAuthRequired: false);
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(request.TempWorkingDirectory))
            {
                LegacyAssemblyHostSubprocess.TryDeleteDirectory(request.TempWorkingDirectory);
            }
        }
    }
}
