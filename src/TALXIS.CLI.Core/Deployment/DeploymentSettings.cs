using System.Text.Json.Serialization;

namespace TALXIS.CLI.Core.Deployment;

/// <summary>
/// Deployment settings in the pac / Power Platform Build Tools JSON format, used to
/// pre-populate connection references and environment variable values during a
/// solution import. Mirrors the file produced by <c>pac solution create-settings</c>.
/// </summary>
public sealed record DeploymentSettings
{
    [JsonPropertyName("ConnectionReferences")]
    public IReadOnlyList<ConnectionReferenceSetting> ConnectionReferences { get; init; } = [];

    [JsonPropertyName("EnvironmentVariables")]
    public IReadOnlyList<EnvironmentVariableSetting> EnvironmentVariables { get; init; } = [];

    /// <summary>True when the file carries neither a connection reference nor an environment variable.</summary>
    public bool IsEmpty => ConnectionReferences.Count == 0 && EnvironmentVariables.Count == 0;
}

/// <summary>A single connection reference entry from a deployment settings file.</summary>
public sealed record ConnectionReferenceSetting
{
    [JsonPropertyName("LogicalName")]
    public string? LogicalName { get; init; }

    [JsonPropertyName("ConnectionId")]
    public string? ConnectionId { get; init; }

    [JsonPropertyName("ConnectorId")]
    public string? ConnectorId { get; init; }

    /// <summary>
    /// How to create the connection when the environment has none. A txc addition to the
    /// format, never handed to Package Deployer.
    /// </summary>
    [JsonPropertyName("Connection")]
    public ConnectionSignInSetting? Connection { get; init; }
}

/// <summary>
/// The connection behind a connection reference, for the settings of a package import.
/// All of it is optional: a connector that needs no sign-in needs none of it.
/// </summary>
public sealed record ConnectionSignInSetting
{
    /// <summary>Identifies the connection in the environment. Defaults to the reference's logical name.</summary>
    [JsonPropertyName("DisplayName")]
    public string? DisplayName { get; init; }

    /// <summary>For example <c>ServicePrincipalOauth</c>; the connector defines the names.</summary>
    [JsonPropertyName("AuthMethod")]
    public string? AuthMethod { get; init; }

    /// <summary>Connection parameters. Take secrets from the environment, as <c>${NAME}</c>.</summary>
    [JsonPropertyName("Parameters")]
    public IReadOnlyDictionary<string, string> Parameters { get; init; } = new Dictionary<string, string>();
}

/// <summary>A single environment variable entry from a deployment settings file.</summary>
public sealed record EnvironmentVariableSetting
{
    [JsonPropertyName("SchemaName")]
    public string? SchemaName { get; init; }

    [JsonPropertyName("Value")]
    public string? Value { get; init; }
}
