namespace TALXIS.CLI.Core.Contracts.Dataverse;

/// <summary>
/// Input for <see cref="IEnvironmentThemeService.SetAsync"/>. Colors are HEX strings (#RGB or #RRGGBB).
/// </summary>
public sealed record ThemeSetOptions(
    string BaseColor,
    string? HeaderBackground = null,
    string? HeaderForeground = null,
    string? HeaderBackgroundHover = null,
    string? HeaderBackgroundPressed = null,
    string? HeaderBackgroundSelected = null,
    string? LogoPath = null,
    string? LogoTooltip = null,
    string? Font = null,
    string? Name = null,
    string? SolutionUniqueName = null);
