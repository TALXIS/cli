using TALXIS.CLI.Platform.PowerPlatform.Control;
using Xunit;

namespace TALXIS.CLI.Tests.Config.Providers.PowerPlatform;

public sealed class SettingValueNormalizerTests
{
    [Theory]
    [InlineData("true", "true")]
    [InlineData("True", "true")]
    [InlineData("1", "true")]
    [InlineData("yes", "true")]
    [InlineData("false", "false")]
    [InlineData("0", "false")]
    [InlineData(" no ", "false")]
    public void Boolean_AcceptsCommonSpellings(string input, string expected)
    {
        Assert.Equal(expected, SettingValueNormalizer.Normalize("S", SettingDataType.Boolean, input));
    }

    [Fact]
    public void Boolean_RejectsGarbage()
    {
        var ex = Assert.Throws<ArgumentException>(() => SettingValueNormalizer.Normalize("S", SettingDataType.Boolean, "maybe"));
        Assert.Contains("Boolean", ex.Message);
    }

    [Theory]
    [InlineData("42", "42")]
    [InlineData(" -7 ", "-7")]
    [InlineData("true", "1")]
    [InlineData("false", "0")]
    public void Number_AcceptsIntegersAndBooleans(string input, string expected)
    {
        Assert.Equal(expected, SettingValueNormalizer.Normalize("S", SettingDataType.Number, input));
    }

    [Fact]
    public void Number_RejectsText()
    {
        Assert.Throws<ArgumentException>(() => SettingValueNormalizer.Normalize("S", SettingDataType.Number, "abc"));
    }

    [Fact]
    public void String_IsPassedThroughUnchanged()
    {
        Assert.Equal(" talxis_theme ", SettingValueNormalizer.Normalize("S", SettingDataType.String, " talxis_theme "));
    }
}
