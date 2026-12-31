using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace TALXIS.CLI.Platform.Dataverse.Application.Sdk;

/// <summary>Dataverse access for the current values of environment variables.</summary>
internal static class EnvironmentVariableManager
{
    private const string DefinitionTable = "environmentvariabledefinition";
    private const string ValueTable = "environmentvariablevalue";

    /// <summary>Makes <paramref name="value"/> the variable's current value.</summary>
    /// <returns>True when it had to be written.</returns>
    /// <exception cref="ArgumentException">The environment has no such variable.</exception>
    public static async Task<bool> SetAsync(
        IOrganizationServiceAsync2 service, string schemaName, string value, CancellationToken ct)
    {
        var definitions = new QueryExpression(DefinitionTable) { ColumnSet = new ColumnSet(false), TopCount = 1 };
        definitions.Criteria.AddCondition("schemaname", ConditionOperator.Equal, schemaName);
        var definition = (await service.RetrieveMultipleAsync(definitions, ct).ConfigureAwait(false)).Entities.FirstOrDefault()
            ?? throw new ArgumentException($"No environment variable named '{schemaName}' was found.");

        var values = new QueryExpression(ValueTable) { ColumnSet = new ColumnSet("value"), TopCount = 1 };
        values.Criteria.AddCondition("environmentvariabledefinitionid", ConditionOperator.Equal, definition.Id);
        var current = (await service.RetrieveMultipleAsync(values, ct).ConfigureAwait(false)).Entities.FirstOrDefault();

        if (current is null)
        {
            await service.CreateAsync(
                new Entity(ValueTable)
                {
                    ["environmentvariabledefinitionid"] = definition.ToEntityReference(),
                    ["value"] = value,
                }, ct).ConfigureAwait(false);
            return true;
        }

        if (string.Equals(current.GetAttributeValue<string>("value"), value, StringComparison.Ordinal))
            return false;

        await service.UpdateAsync(new Entity(ValueTable, current.Id) { ["value"] = value }, ct).ConfigureAwait(false);
        return true;
    }
}
