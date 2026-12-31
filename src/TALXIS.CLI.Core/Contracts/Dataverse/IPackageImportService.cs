namespace TALXIS.CLI.Core.Contracts.Dataverse;

/// <summary>
/// Input for <see cref="IPackageImportService.ImportAsync"/>.
/// </summary>
public sealed record PackageImportRequest(
    string? ProfileName,
    string PackagePath,
    string? Settings,
    string? LogFile,
    bool LogConsole,
    bool Verbose,
    string? NuGetPackageName,
    string? NuGetPackageVersion,
    /// <summary>
    /// Temporary working directory created by NuGet restore. Service is responsible for
    /// deleting it after the import attempt, regardless of outcome.
    /// </summary>
    string? TempWorkingDirectory,
    /// <summary>Path of a deployment settings file to apply. Excludes <see cref="SettingsName"/>.</summary>
    string? SettingsFile = null,
    /// <summary>
    /// Name of a deployment settings file inside the package: <c>DeploymentSettings/&lt;name&gt;.json</c>
    /// in its assets folder.
    /// </summary>
    string? SettingsName = null);

/// <summary>
/// Result of a single package import attempt.
/// </summary>
public sealed record PackageImportResult(
    bool Succeeded,
    string? ErrorMessage,
    string? LogFilePath,
    string? CmtLogFilePath,
    /// <summary>
    /// Set when the configured credential requires interactive reauthentication
    /// (equivalent to an MSAL UI-required prompt). The command layer should translate this
    /// into a user-facing hint, without taking a dependency on MSAL types.
    /// </summary>
    bool InteractiveAuthRequired);

/// <summary>
/// Provider-agnostic service for running a deployable-package import into the target environment.
/// </summary>
public interface IPackageImportService
{
    /// <summary>
    /// Imports the package. With deployment settings, the connections they name are found or
    /// created first, and nothing is imported when one of them can't be used.
    /// </summary>
    /// <exception cref="ArgumentException">The deployment settings are missing, malformed or can't be satisfied.</exception>
    Task<PackageImportResult> ImportAsync(PackageImportRequest request, CancellationToken ct);
}
