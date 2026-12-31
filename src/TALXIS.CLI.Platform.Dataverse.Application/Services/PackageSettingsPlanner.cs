using System.Text;
using System.Text.Json;
using TALXIS.CLI.Core.Deployment;
using TALXIS.CLI.Core.Platforms.PowerPlatform;
using TALXIS.CLI.Core.Resolution;
using TALXIS.CLI.Platform.Dataverse.Application.Sdk;

namespace TALXIS.CLI.Platform.Dataverse.Application.Services;

/// <summary>A connection reference to bind.</summary>
/// <param name="ConnectionId">An existing connection the settings name; null to find or create one.</param>
/// <param name="Parameters">Connection parameters, secrets included. Never logged.</param>
/// <param name="MissingVariables">Environment variables that <paramref name="Parameters"/> need and that are not set.</param>
internal sealed record PlannedPackageReference(
    string LogicalName,
    string Connector,
    string? ConnectionId,
    string ConnectionName,
    string? AuthMethod,
    IReadOnlyDictionary<string, string> Parameters,
    IReadOnlyList<string> MissingVariables);

/// <summary>An environment variable value to assign.</summary>
internal sealed record PlannedPackageVariable(string SchemaName, string Value);

/// <summary>A reference with the connection it gets.</summary>
internal sealed record BoundPackageReference(string LogicalName, string ApiId, string ConnectionId);

/// <summary>What the settings mean for one package, before anything is looked up in the environment.</summary>
internal sealed record PackageSettingsPlan(
    IReadOnlyList<PackageSolution> Solutions,
    IReadOnlyList<PlannedPackageReference> References,
    IReadOnlyList<PlannedPackageVariable> Variables,
    IReadOnlyList<string> Warnings);

/// <summary>The decisions of a package import with deployment settings that need no I/O.</summary>
internal static class PackageSettingsPlanner
{
    // Package Deployer reads this runtime setting right before it imports the solution.
    private const string RuntimeSettingSuffix = "_DeploymentSettings";

    /// <summary>
    /// Reconciles the settings with what the package's solutions declare. An entry no solution
    /// declares, or without a value, is a warning. A value whose environment variable is not set
    /// counts as having none, so the target environment keeps its own.
    /// </summary>
    /// <exception cref="ArgumentException">The settings contradict themselves or name no usable connection.</exception>
    public static PackageSettingsPlan Plan(
        DeploymentSettings settings, IReadOnlyList<PackageSolution> solutions, IEnvironmentReader environment)
    {
        ArgumentNullException.ThrowIfNull(settings);
        RejectDuplicates("connection reference", settings.ConnectionReferences.Select(r => r.LogicalName!));
        RejectDuplicates("environment variable", settings.EnvironmentVariables.Select(v => v.SchemaName!));

        var warnings = new List<string>();
        var references = new List<PlannedPackageReference>();
        foreach (var setting in settings.ConnectionReferences)
        {
            var declared = solutions.SelectMany(s => s.ConnectionReferences).FirstOrDefault(r => Same(r.LogicalName, setting.LogicalName));
            if (declared is null)
                warnings.Add($"No solution in the package has the connection reference '{setting.LogicalName}' from the deployment settings; skipping it.");
            else
                references.Add(PlanReference(setting, declared, environment));
        }

        var variables = new List<PlannedPackageVariable>();
        foreach (var setting in settings.EnvironmentVariables)
        {
            var declared = solutions.SelectMany(s => s.EnvironmentVariables).FirstOrDefault(v => Same(v, setting.SchemaName));
            var (value, missing) = EnvironmentPlaceholders.Expand(setting.Value, environment);

            if (declared is null)
                warnings.Add($"No solution in the package has the environment variable '{setting.SchemaName}' from the deployment settings; skipping it.");
            else if (missing.Count > 0)
                warnings.Add($"'{declared}' keeps its value in the environment: {string.Join(", ", missing)} is not set.");
            else if (string.IsNullOrWhiteSpace(value))
                warnings.Add($"'{declared}' has no value in the deployment settings; skipping it.");
            else
                variables.Add(new PlannedPackageVariable(declared, value));
        }

        return new PackageSettingsPlan(solutions, references, variables, warnings);
    }

    /// <summary>
    /// Adds the connections and values to the runtime settings string of Package Deployer, for each
    /// solution the ones it declares.
    /// </summary>
    public static string? AddToRuntimeSettings(
        string? runtimeSettings, PackageSettingsPlan plan, IReadOnlyList<BoundPackageReference> bound)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(runtimeSettings))
            parts.Add(runtimeSettings);

        foreach (var solution in plan.Solutions)
        {
            var references = bound.Where(b => solution.ConnectionReferences.Any(r => Same(r.LogicalName, b.LogicalName))).ToList();
            var variables = plan.Variables.Where(v => solution.EnvironmentVariables.Any(d => Same(d, v.SchemaName))).ToList();
            if (references.Count == 0 && variables.Count == 0)
                continue;

            // Only the fields of the standard format: how a connection signs in stays in txc.
            var json = JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["EnvironmentVariables"] = variables.Select(v => new Dictionary<string, string>
                {
                    ["SchemaName"] = v.SchemaName,
                    ["Value"] = v.Value,
                }),
                ["ConnectionReferences"] = references.Select(r => new Dictionary<string, string>
                {
                    ["LogicalName"] = r.LogicalName,
                    ["ConnectionId"] = r.ConnectionId,
                    ["ConnectorId"] = ConnectorIds.ToPath(r.ApiId),
                }),
            });
            parts.Add($"{solution.UniqueName}{RuntimeSettingSuffix}={Convert.ToBase64String(Encoding.UTF8.GetBytes(json))}");
        }

        return parts.Count == 0 ? null : string.Join('|', parts);
    }

    /// <summary>Two sources for the same solution's settings would silently overrule each other.</summary>
    /// <exception cref="ArgumentException">The string already carries deployment settings for one of the solutions.</exception>
    public static void RejectConflict(string? runtimeSettings, PackageSettingsPlan plan)
    {
        var given = (runtimeSettings ?? string.Empty).Split('|').Select(s => s.Split('=')[0].Trim()).ToList();
        var conflict = plan.Solutions.Select(s => s.UniqueName + RuntimeSettingSuffix).FirstOrDefault(key => given.Any(g => Same(g, key)));
        if (conflict is not null)
            throw new ArgumentException($"--settings already carries {conflict}. Use either that or a deployment settings file.");
    }

    private static PlannedPackageReference PlanReference(
        ConnectionReferenceSetting setting, PackageConnectionReference declared, IEnvironmentReader environment)
    {
        var connector = string.IsNullOrWhiteSpace(setting.ConnectorId) ? declared.ConnectorId : setting.ConnectorId;
        if (string.IsNullOrWhiteSpace(connector))
            throw new ArgumentException($"Connection reference '{declared.LogicalName}' names no connector. Add its 'ConnectorId' to the deployment settings.");

        var (connectionId, missingId) = EnvironmentPlaceholders.Expand(setting.ConnectionId, environment);
        if (missingId.Count > 0)
            throw new ArgumentException($"The 'ConnectionId' of '{declared.LogicalName}' needs {string.Join(", ", missingId)}, which is not set.");

        var parameters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var missing = new List<string>();
        foreach (var (name, raw) in setting.Connection?.Parameters ?? new Dictionary<string, string>())
        {
            var (value, notSet) = EnvironmentPlaceholders.Expand(raw, environment);
            missing.AddRange(notSet);
            if (value is not null && !parameters.TryAdd(name, value))
                throw new ArgumentException($"The connection of '{declared.LogicalName}' has the parameter '{name}' more than once.");
        }

        var connectionName = setting.Connection?.DisplayName;
        return new PlannedPackageReference(
            declared.LogicalName,
            ConnectorIds.ToShort(connector),
            string.IsNullOrWhiteSpace(connectionId) ? null : connectionId.Trim(),
            string.IsNullOrWhiteSpace(connectionName) ? declared.LogicalName : connectionName.Trim(),
            setting.Connection?.AuthMethod,
            parameters,
            missing.Distinct(StringComparer.Ordinal).ToList());
    }

    private static void RejectDuplicates(string kind, IEnumerable<string> names)
    {
        var duplicate = names.GroupBy(n => n, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException($"The deployment settings have the {kind} '{duplicate.Key}' more than once.");
    }

    // Dataverse names are not case-sensitive.
    private static bool Same(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
