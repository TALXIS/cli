using DotMake.CommandLine;
using Microsoft.Extensions.Logging;
using TALXIS.CLI.Core;
using TALXIS.CLI.Core.Contracts.Dataverse;
using TALXIS.CLI.Core.DependencyInjection;
using TALXIS.CLI.Logging;

namespace TALXIS.CLI.Features.Environment.Theme;

/// <summary>
/// <c>txc environment theme get</c> - shows which web resource CustomThemeDefinition points to and its XML.
/// </summary>
[CliReadOnly]
[CliCommand(
    Name = "get",
    Description = "Shows the modern app theme of the LIVE environment: the CustomThemeDefinition value and the theme XML."
)]
public class ThemeGetCliCommand : ProfiledCliCommand
{
    protected override ILogger Logger { get; } = TxcLoggerFactory.CreateLogger(nameof(ThemeGetCliCommand));

    protected override async Task<int> ExecuteAsync()
    {
        var service = TxcServices.Get<IEnvironmentThemeService>();
        var theme = await service.GetAsync(Profile, CancellationToken.None).ConfigureAwait(false);

        OutputFormatter.WriteData(
            new
            {
                isDefault = theme.ThemeWebResourceName is null,
                theme = theme.ThemeWebResourceName,
                themeId = theme.ThemeWebResourceId,
                xml = theme.ThemeXml,
            },
            _ =>
            {
#pragma warning disable TXC003
                if (theme.ThemeWebResourceName is null)
                {
                    OutputWriter.WriteLine("No custom theme is set; apps use the default theme.");
                    return;
                }

                OutputWriter.WriteLine($"CustomThemeDefinition: {theme.ThemeWebResourceName}");
                OutputWriter.WriteLine(theme.ThemeXml ?? "(web resource not found)");
#pragma warning restore TXC003
            });

        return ExitSuccess;
    }
}
