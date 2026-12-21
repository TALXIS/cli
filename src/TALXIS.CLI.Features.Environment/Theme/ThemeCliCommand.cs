using DotMake.CommandLine;

namespace TALXIS.CLI.Features.Environment.Theme;

/// <summary>
/// <c>txc environment theme</c> - manage the modern model-driven app theme of an environment.
/// </summary>
[CliCommand(
    Name = "theme",
    Description = "Manage the modern model-driven app theme (CustomThemeDefinition setting, theme and logo web resources).",
    Children = new[] { typeof(ThemeGetCliCommand), typeof(ThemeSetCliCommand), typeof(ThemeResetCliCommand) },
    ShortFormAutoGenerate = CliNameAutoGenerate.None
)]
public class ThemeCliCommand
{
    public void Run(CliContext context)
    {
        context.ShowHelp();
    }
}
