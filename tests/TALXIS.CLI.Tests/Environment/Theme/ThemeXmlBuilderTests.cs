using System.Xml.Linq;
using TALXIS.CLI.Platform.Dataverse.Application.Sdk;
using Xunit;

namespace TALXIS.CLI.Tests.Environment.Theme;

public sealed class ThemeXmlBuilderTests
{
    [Fact]
    public void Build_BaseColorOnly_HasNoHeaderElement()
    {
        var xml = XElement.Parse(ThemeXmlBuilder.Build(ThemeColor.Parse("#00ff00", "x"), null, null, null, null));

        Assert.Equal("CustomTheme", xml.Name.LocalName);
        Assert.Equal("#00FF00", (string?)xml.Attribute("basePaletteColor"));
        Assert.Single(xml.Attributes());
        Assert.Empty(xml.Elements());
    }

    [Fact]
    public void Build_Full_WritesAllAttributesInCamelCase()
    {
        var header = AppHeaderColorDeriver.Derive(ThemeColor.Black);
        var xml = XElement.Parse(ThemeXmlBuilder.Build(
            ThemeColor.Parse("#212121", "x"), header, "talxis_theme_logo.svg", "NETWORG", "'Segoe UI', sans-serif"));

        Assert.Equal("talxis_theme_logo.svg", (string?)xml.Attribute("logoWebResource"));
        Assert.Equal("NETWORG", (string?)xml.Attribute("logoTooltip"));
        Assert.Equal("'Segoe UI', sans-serif", (string?)xml.Attribute("font"));

        var colors = xml.Element("AppHeaderColors");
        Assert.NotNull(colors);
        Assert.Equal(
            new[]
            {
                "background", "foreground", "backgroundHover", "foregroundHover",
                "backgroundPressed", "foregroundPressed", "backgroundSelected", "foregroundSelected",
            },
            colors!.Attributes().Select(a => a.Name.LocalName));
        Assert.Equal("#000000", (string?)colors.Attribute("background"));
        Assert.Equal("#FFFFFF", (string?)colors.Attribute("foreground"));
    }
}
