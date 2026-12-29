namespace TALXIS.CLI.Core.Contracts.Dataverse;

/// <summary>
/// Outcome of <see cref="IEnvironmentThemeService.SetAsync"/>.
/// </summary>
public sealed record ThemeSetResult(
    string ThemeWebResourceName,
    Guid ThemeWebResourceId,
    string? LogoWebResourceName,
    Guid? LogoWebResourceId,
    string ThemeXml,
    string? SolutionUniqueName);
