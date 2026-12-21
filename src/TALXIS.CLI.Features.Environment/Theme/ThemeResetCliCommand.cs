using DotMake.CommandLine;
using Microsoft.Extensions.Logging;
using TALXIS.CLI.Core;
using TALXIS.CLI.Core.Contracts.Dataverse;
using TALXIS.CLI.Core.DependencyInjection;
using TALXIS.CLI.Logging;

namespace TALXIS.CLI.Features.Environment.Theme;

/// <summary>
/// <c>txc environment theme reset</c> - removes the environment-level CustomThemeDefinition value.
/// </summary>
[CliIdempotent]
[CliCommand(
    Name = "reset",
    Description = "Removes the environment-level CustomThemeDefinition value of the LIVE environment so apps go back to the default theme. The theme and logo web resources are kept."
)]
public class ThemeResetCliCommand : ProfiledCliCommand
{
    protected override ILogger Logger { get; } = TxcLoggerFactory.CreateLogger(nameof(ThemeResetCliCommand));

    protected override async Task<int> ExecuteAsync()
    {
        var service = TxcServices.Get<IEnvironmentThemeService>();
        var previous = await service.ResetAsync(Profile, CancellationToken.None).ConfigureAwait(false);

        var message = previous is null
            ? "No custom theme was set; nothing to reset."
            : $"Custom theme '{previous}' removed; apps use the default theme. Its web resources were kept.";
        OutputFormatter.WriteResult("succeeded", message);
        return ExitSuccess;
    }
}
