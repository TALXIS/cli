using System.Xml.Linq;

namespace TALXIS.CLI.Platform.Dataverse.Application.Sdk;

/// <summary>
/// Builds the <c>CustomTheme</c> XML that the <c>CustomThemeDefinition</c> setting points to.
/// </summary>
internal static class ThemeXmlBuilder
{
    public static string Build(
        ThemeColor baseColor,
        AppHeaderColorSet? header,
        string? logoWebResourceName,
        string? logoTooltip,
        string? font)
    {
        var root = new XElement("CustomTheme", new XAttribute("basePaletteColor", baseColor.ToHex()));

        if (!string.IsNullOrWhiteSpace(font)) root.Add(new XAttribute("font", font));
        if (!string.IsNullOrWhiteSpace(logoWebResourceName)) root.Add(new XAttribute("logoWebResource", logoWebResourceName));
        if (!string.IsNullOrWhiteSpace(logoTooltip)) root.Add(new XAttribute("logoTooltip", logoTooltip));

        if (header is not null)
        {
            root.Add(new XElement("AppHeaderColors",
                new XAttribute("background", header.Background.ToHex()),
                new XAttribute("foreground", header.Foreground.ToHex()),
                new XAttribute("backgroundHover", header.BackgroundHover.ToHex()),
                new XAttribute("foregroundHover", header.ForegroundHover.ToHex()),
                new XAttribute("backgroundPressed", header.BackgroundPressed.ToHex()),
                new XAttribute("foregroundPressed", header.ForegroundPressed.ToHex()),
                new XAttribute("backgroundSelected", header.BackgroundSelected.ToHex()),
                new XAttribute("foregroundSelected", header.ForegroundSelected.ToHex())));
        }

        return root.ToString(SaveOptions.None);
    }
}
