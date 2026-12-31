using System.Text.RegularExpressions;
using TALXIS.CLI.Core.Resolution;

namespace TALXIS.CLI.Core.Deployment;

/// <summary>
/// Fills <c>${NAME}</c> in a settings value from the environment variables of the process, so a
/// committed settings file carries no secret.
/// </summary>
public static partial class EnvironmentPlaceholders
{
    /// <returns>
    /// The value and the variables that are not set or empty. When there are any, the value is
    /// null: a half-filled value is never usable.
    /// </returns>
    public static (string? Value, IReadOnlyList<string> Missing) Expand(string? value, IEnvironmentReader environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        if (string.IsNullOrEmpty(value))
            return (value, []);

        var missing = new List<string>();
        var expanded = Placeholder().Replace(value, match =>
        {
            var name = match.Groups[1].Value;
            var content = environment.Get(name);
            if (!string.IsNullOrWhiteSpace(content))
                return content;

            missing.Add(name);
            return string.Empty;
        });

        return missing.Count == 0 ? (expanded, []) : (null, missing.Distinct(StringComparer.Ordinal).ToList());
    }

    [GeneratedRegex(@"\$\{([A-Za-z_][A-Za-z0-9_]*)\}", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();
}
