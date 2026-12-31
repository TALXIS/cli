using TALXIS.CLI.Core.Model;

namespace TALXIS.CLI.Core.Platforms.PowerPlatform;

/// <summary>
/// The Power Platform environment id as the environment's own Dataverse reports it.
/// The control plane does not talk to Dataverse, so it asks through this contract.
/// </summary>
public interface IDataverseEnvironmentIdSource
{
    /// <summary>The environment id, or null when Dataverse can't be reached or does not say.</summary>
    Task<Guid?> TryReadAsync(Connection connection, Credential credential, CancellationToken ct);
}
