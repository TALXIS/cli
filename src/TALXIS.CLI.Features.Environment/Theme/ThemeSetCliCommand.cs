using DotMake.CommandLine;
using Microsoft.Extensions.Logging;
using TALXIS.CLI.Core;
using TALXIS.CLI.Core.Contracts.Dataverse;
using TALXIS.CLI.Core.DependencyInjection;
using TALXIS.CLI.Logging;

namespace TALXIS.CLI.Features.Environment.Theme;

/// <summary>
/// <c>txc environment theme set</c> - builds the theme XML, uploads the theme and logo web resources,
/// publishes them and points <c>CustomThemeDefinition</c> at the theme.
/// </summary>
[CliIdempotent]
[CliCommand(
    Name = "set",
    Description = "Sets the modern app theme of the LIVE environment: generates the CustomTheme XML, creates or updates the theme and logo web resources, publishes them and sets the CustomThemeDefinition setting. Apps must use the new look to show it."
)]
public class ThemeSetCliCommand : ProfiledCliCommand
{
    protected override ILogger Logger { get; } = TxcLoggerFactory.CreateLogger(nameof(ThemeSetCliCommand));

    [CliOption(Name = "--base-color", Description = "Seed color of the theme palette (HEX, e.g. #212121).", Required = true)]
    public string BaseColor { get; set; } = null!;

    [CliOption(Name = "--header-background", Description = "App header background (HEX). Adds an AppHeaderColors element; defaults to the base color when another --header-* option is given.", Required = false)]
    public string? HeaderBackground { get; set; }

    [CliOption(Name = "--header-foreground", Description = "App header text color (HEX). Defaults to white or black, whichever contrasts better.", Required = false)]
    public string? HeaderForeground { get; set; }

    [CliOption(Name = "--header-background-hover", Description = "App header hover background (HEX). Derived from the header background when omitted.", Required = false)]
    public string? HeaderBackgroundHover { get; set; }

    [CliOption(Name = "--header-background-pressed", Description = "App header pressed background (HEX). Derived from the header background when omitted.", Required = false)]
    public string? HeaderBackgroundPressed { get; set; }

    [CliOption(Name = "--header-background-selected", Description = "App header selected background (HEX). Derived from the header background when omitted.", Required = false)]
    public string? HeaderBackgroundSelected { get; set; }

    [CliOption(Name = "--logo", Description = "Path to a logo image (.svg, .png, .jpg, .gif, .ico). Recommended size 156x48 px. Uploaded as '<name>_logo.<ext>'.", Required = false)]
    public string? Logo { get; set; }

    [CliOption(Name = "--logo-tooltip", Description = "Tooltip shown over the logo.", Required = false)]
    public string? LogoTooltip { get; set; }

    [CliOption(Name = "--font", Description = "CSS font-family for the theme, e.g. \"'Segoe UI', sans-serif\".", Required = false)]
    public string? Font { get; set; }

    [CliOption(Name = "--name", Description = "Unique name of the theme web resource, including the publisher prefix (e.g. contoso_theme). Defaults to '<solution publisher prefix>_customtheme' when --solution is given.", Required = false)]
    public string? Name { get; set; }

    [CliOption(Name = "--solution", Description = "Unique name of an unmanaged solution to add the web resources and the setting value to.", Required = false)]
    public string? Solution { get; set; }

    protected override async Task<int> ExecuteAsync()
    {
        var options = new ThemeSetOptions(
            BaseColor,
            HeaderBackground,
            HeaderForeground,
            HeaderBackgroundHover,
            HeaderBackgroundPressed,
            HeaderBackgroundSelected,
            Logo is null ? null : Path.GetFullPath(Logo),
            LogoTooltip,
            Font,
            Name,
            Solution);

        var service = TxcServices.Get<IEnvironmentThemeService>();
        var result = await service.SetAsync(Profile, options, CancellationToken.None).ConfigureAwait(false);

        OutputFormatter.WriteData(
            new
            {
                status = "succeeded",
                theme = result.ThemeWebResourceName,
                themeId = result.ThemeWebResourceId,
                logo = result.LogoWebResourceName,
                logoId = result.LogoWebResourceId,
                solution = result.SolutionUniqueName,
                xml = result.ThemeXml,
            },
            _ =>
            {
#pragma warning disable TXC003
                OutputWriter.WriteLine($"Theme '{result.ThemeWebResourceName}' published and set as CustomThemeDefinition.");
                if (result.LogoWebResourceName is not null) OutputWriter.WriteLine($"Logo: {result.LogoWebResourceName}");
                if (result.SolutionUniqueName is not null) OutputWriter.WriteLine($"Added to solution: {result.SolutionUniqueName}");
                OutputWriter.WriteLine(result.ThemeXml);
#pragma warning restore TXC003
            });

        return ExitSuccess;
    }
}
