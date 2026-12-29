using TALXIS.CLI.Core.Contracts.Dataverse;
using TALXIS.CLI.Platform.Dataverse.Application.Sdk;
using Xunit;

namespace TALXIS.CLI.Tests.Environment.Theme;

public sealed class ThemeManagerTests
{
    private static readonly ThemeColor Base = ThemeColor.Parse("#212121", "x");

    [Fact]
    public void BuildHeader_NoHeaderOptions_ReturnsNull()
    {
        Assert.Null(ThemeManager.BuildHeader(new ThemeSetOptions("#212121"), Base));
    }

    [Fact]
    public void BuildHeader_OnlyForeground_UsesBaseColorAsBackground()
    {
        var header = ThemeManager.BuildHeader(new ThemeSetOptions("#212121", HeaderForeground: "#FFFFFF"), Base);

        Assert.NotNull(header);
        Assert.Equal("#212121", header!.Background.ToHex());
        Assert.Equal("#FFFFFF", header.Foreground.ToHex());
    }

    [Fact]
    public void BuildHeader_InvalidColor_NamesTheOption()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            ThemeManager.BuildHeader(new ThemeSetOptions("#212121", HeaderBackgroundPressed: "nope"), Base));
        Assert.Contains("--header-background-pressed", ex.Message);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("\"\"", null)]
    [InlineData("talxis_theme", "talxis_theme")]
    [InlineData("\"talxis_theme\"", "talxis_theme")]
    public void NormalizeSettingValue_StripsJsonQuotes(string? input, string? expected)
    {
        Assert.Equal(expected, ThemeManager.NormalizeSettingValue(input));
    }
}
