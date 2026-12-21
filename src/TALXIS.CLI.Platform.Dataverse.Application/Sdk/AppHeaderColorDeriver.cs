namespace TALXIS.CLI.Platform.Dataverse.Application.Sdk;

/// <summary>
/// Fills in the app header colors that weren't given, starting from the header background.
/// </summary>
internal static class AppHeaderColorDeriver
{
    private const double HoverShift = 0.19;
    private const double PressedShift = 0.29;
    private const double SelectedShift = 0.44;

    // Below this luminance the hover/pressed/selected states get lighter instead of darker,
    // which matches Microsoft's black-header sample (#000000 -> #313131 / #494949 / #717171).
    private const double DarkLuminanceThreshold = 0.05;

    public static AppHeaderColorSet Derive(
        ThemeColor background,
        ThemeColor? foreground = null,
        ThemeColor? backgroundHover = null,
        ThemeColor? backgroundPressed = null,
        ThemeColor? backgroundSelected = null)
    {
        var fg = foreground ?? PickForeground(background);
        var target = background.RelativeLuminance < DarkLuminanceThreshold ? ThemeColor.White : ThemeColor.Black;

        return new AppHeaderColorSet(
            Background: background,
            Foreground: fg,
            BackgroundHover: backgroundHover ?? background.MixWith(target, HoverShift),
            ForegroundHover: fg,
            BackgroundPressed: backgroundPressed ?? background.MixWith(target, PressedShift),
            ForegroundPressed: fg,
            BackgroundSelected: backgroundSelected ?? background.MixWith(target, SelectedShift),
            ForegroundSelected: fg);
    }

    public static ThemeColor PickForeground(ThemeColor background)
        => background.ContrastWith(ThemeColor.White) >= background.ContrastWith(ThemeColor.Black)
            ? ThemeColor.White
            : ThemeColor.Black;
}
