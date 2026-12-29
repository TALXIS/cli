using TALXIS.CLI.Platform.Dataverse.Application.Sdk;
using Xunit;

namespace TALXIS.CLI.Tests.Environment.Theme;

public sealed class AppHeaderColorDeriverTests
{
    [Fact]
    public void Derive_BlackHeader_MatchesMicrosoftSample()
    {
        var set = AppHeaderColorDeriver.Derive(ThemeColor.Black);

        Assert.Equal("#FFFFFF", set.Foreground.ToHex());
        Assert.Equal("#303030", set.BackgroundHover.ToHex());
        Assert.Equal("#4A4A4A", set.BackgroundPressed.ToHex());
        Assert.Equal("#707070", set.BackgroundSelected.ToHex());
    }

    [Fact]
    public void Derive_DarkHeader_StatesGetLighter()
    {
        var bg = ThemeColor.Parse("#212121", "x");
        var set = AppHeaderColorDeriver.Derive(bg);

        Assert.True(set.BackgroundHover.RelativeLuminance > bg.RelativeLuminance);
        Assert.True(set.BackgroundPressed.RelativeLuminance > set.BackgroundHover.RelativeLuminance);
        Assert.Equal("#FFFFFF", set.ForegroundHover.ToHex());
    }

    [Fact]
    public void Derive_LightHeader_StatesGetDarkerAndTextIsBlack()
    {
        var bg = ThemeColor.Parse("#F3F2F1", "x");
        var set = AppHeaderColorDeriver.Derive(bg);

        Assert.Equal("#000000", set.Foreground.ToHex());
        Assert.True(set.BackgroundHover.RelativeLuminance < bg.RelativeLuminance);
        Assert.True(set.BackgroundSelected.RelativeLuminance < set.BackgroundPressed.RelativeLuminance);
    }

    [Fact]
    public void Derive_ExplicitValuesWin()
    {
        var set = AppHeaderColorDeriver.Derive(
            ThemeColor.Parse("#12783F", "x"),
            foreground: ThemeColor.Parse("#EEEEEE", "x"),
            backgroundHover: ThemeColor.Parse("#165A31", "x"));

        Assert.Equal("#EEEEEE", set.Foreground.ToHex());
        Assert.Equal("#EEEEEE", set.ForegroundSelected.ToHex());
        Assert.Equal("#165A31", set.BackgroundHover.ToHex());
    }
}
