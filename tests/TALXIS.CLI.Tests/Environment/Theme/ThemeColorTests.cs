using TALXIS.CLI.Platform.Dataverse.Application.Sdk;
using Xunit;

namespace TALXIS.CLI.Tests.Environment.Theme;

public sealed class ThemeColorTests
{
    [Theory]
    [InlineData("#212121", "#212121")]
    [InlineData("212121", "#212121")]
    [InlineData("#abc", "#AABBCC")]
    [InlineData(" #ffffff ", "#FFFFFF")]
    public void TryParse_AcceptsHexForms(string input, string expected)
    {
        Assert.True(ThemeColor.TryParse(input, out var color));
        Assert.Equal(expected, color.ToHex());
    }

    [Theory]
    [InlineData("")]
    [InlineData("red")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    public void TryParse_RejectsInvalid(string input)
    {
        Assert.False(ThemeColor.TryParse(input, out _));
    }

    [Fact]
    public void Parse_Invalid_ThrowsArgumentExceptionNamingTheOption()
    {
        var ex = Assert.Throws<ArgumentException>(() => ThemeColor.Parse("blue", "--base-color"));
        Assert.Contains("--base-color", ex.Message);
    }

    [Fact]
    public void MixWith_HalfWayToWhite()
    {
        Assert.Equal("#808080", ThemeColor.Black.MixWith(ThemeColor.White, 0.5).ToHex());
    }

    [Fact]
    public void ContrastWith_BlackAndWhite_Is21()
    {
        Assert.Equal(21.0, ThemeColor.Black.ContrastWith(ThemeColor.White), 3);
    }
}
