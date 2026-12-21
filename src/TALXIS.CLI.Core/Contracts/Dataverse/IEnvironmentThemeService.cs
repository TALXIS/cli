namespace TALXIS.CLI.Core.Contracts.Dataverse;

/// <summary>
/// Manages the modern model-driven app theme (the <c>CustomThemeDefinition</c> setting and its web resources).
/// </summary>
public interface IEnvironmentThemeService
{
    Task<ThemeSetResult> SetAsync(string? profileName, ThemeSetOptions options, CancellationToken ct);

    Task<ThemeInfo> GetAsync(string? profileName, CancellationToken ct);

    /// <summary>
    /// Removes the environment-level theme value so apps fall back to the default theme.
    /// Returns the web resource name the setting pointed to, or <c>null</c> when none was set.
    /// </summary>
    Task<string?> ResetAsync(string? profileName, CancellationToken ct);
}
