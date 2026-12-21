using DotMake.CommandLine;
using Microsoft.Extensions.Logging;
using TALXIS.CLI.Core;
using TALXIS.CLI.Core.DependencyInjection;
using TALXIS.CLI.Core.Platforms.PowerPlatform;
using TALXIS.CLI.Logging;

namespace TALXIS.CLI.Features.Environment.Setting;

/// <summary>
/// <c>txc environment setting update</c> — updates a single environment
/// setting. The correct backend is resolved automatically.
/// </summary>
[CliIdempotent]
[CliCommand(
    Name = "set",
    Description = "Sets a Dataverse environment-level setting on the LIVE connected environment. Requires an active profile. For LOCAL CLI preferences, use 'config setting set' instead."
)]
public class SettingSetCliCommand : ProfiledCliCommand
{
    protected override ILogger Logger { get; } = TxcLoggerFactory.CreateLogger(nameof(SettingSetCliCommand));

    [CliArgument(Description = "Name of the setting to set (e.g. PowerApps_AllowCodeApps, isauditenabled).")]
    public required string Name { get; set; }

    [CliArgument(Description = "Value to set. Booleans (true/false) and integers are auto-coerced.")]
    public required string Value { get; set; }

    [CliOption(Name = "--app", Description = "Unique name of a model-driven app. Sets an app-level value of a Dataverse setting definition instead of the environment-level one.", Required = false)]
    public string? App { get; set; }

    [CliOption(Name = "--solution", Description = "Unique name of an unmanaged solution to add the setting value to (Dataverse setting definitions only).", Required = false)]
    public string? Solution { get; set; }

    protected override async Task<int> ExecuteAsync()
    {
        var service = TxcServices.Get<IEnvironmentSettingsService>();
        await service.UpdateAsync(Profile, Name, Value, App, Solution, CancellationToken.None)
            .ConfigureAwait(false);

        var scope = string.IsNullOrWhiteSpace(App) ? string.Empty : $" for app '{App}'";
        OutputFormatter.WriteResult("succeeded", $"Setting '{Name}' updated to '{Value}'{scope}.");
        return ExitSuccess;
    }
}
