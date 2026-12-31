using TALXIS.CLI.Core.Deployment;
using TALXIS.CLI.Core.Resolution;
using Xunit;

namespace TALXIS.CLI.Tests.Deployment;

public class EnvironmentPlaceholdersTests
{
    [Theory]
    [InlineData("${A}", "one")]
    [InlineData("https://${A}/${B}?x=1", "https://one/t=w&o|?x=1")]
    [InlineData("plain $A {B} $${", "plain $A {B} $${")]
    [InlineData("", "")]
    [InlineData(null, null)]
    public void FillsInWhatIsSet(string? value, string? expected)
        => Assert.Equal(expected, EnvironmentPlaceholders.Expand(value, new Variables(("A", "one"), ("B", "t=w&o|"))).Value);

    [Fact]
    public void AValueIsNotExpandedTwice()
        => Assert.Equal("${B}", EnvironmentPlaceholders.Expand("${A}", new Variables(("A", "${B}"), ("B", "x"))).Value);

    [Fact]
    public void UnsetAndEmptyVariables_AreNamed_AndLeaveNoHalfFilledValue()
    {
        var (value, missing) = EnvironmentPlaceholders.Expand("${A}-${B}-${C}-${B}", new Variables(("A", "one"), ("C", " ")));

        Assert.Null(value);
        Assert.Equal(["B", "C"], missing);
    }
}

/// <summary>A fixed set of environment variables.</summary>
internal sealed class Variables(params (string Name, string Value)[] values) : IEnvironmentReader
{
    public string? Get(string name) => values.Where(v => v.Name == name).Select(v => v.Value).FirstOrDefault();
    public string GetCurrentDirectory() => Directory.GetCurrentDirectory();
}
