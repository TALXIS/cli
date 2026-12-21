namespace TALXIS.CLI.Platform.Dataverse.Application.Sdk;

/// <summary>
/// The eight colors of the <c>AppHeaderColors</c> element of a custom theme.
/// </summary>
internal sealed record AppHeaderColorSet(
    ThemeColor Background,
    ThemeColor Foreground,
    ThemeColor BackgroundHover,
    ThemeColor ForegroundHover,
    ThemeColor BackgroundPressed,
    ThemeColor ForegroundPressed,
    ThemeColor BackgroundSelected,
    ThemeColor ForegroundSelected);
