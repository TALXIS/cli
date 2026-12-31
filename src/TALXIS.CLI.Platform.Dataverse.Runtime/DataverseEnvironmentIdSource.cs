using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TALXIS.CLI.Core.Model;
using TALXIS.CLI.Core.Platforms.PowerPlatform;

namespace TALXIS.CLI.Platform.Dataverse.Runtime;

/// <summary>
/// Reads the environment id from the organization details of a Dataverse connection.
/// An id never changes for a URL while the process runs, so each URL is asked once.
/// </summary>
internal sealed class DataverseEnvironmentIdSource : IDataverseEnvironmentIdSource
{
    private readonly IDataverseConnectionFactory _factory;
    private readonly ILogger _logger;
    private readonly ConcurrentDictionary<string, Guid> _known = new(StringComparer.OrdinalIgnoreCase);

    public DataverseEnvironmentIdSource(
        IDataverseConnectionFactory factory, ILogger<DataverseEnvironmentIdSource>? logger = null)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _logger = logger ?? NullLogger<DataverseEnvironmentIdSource>.Instance;
    }

    public async Task<Guid?> TryReadAsync(Connection connection, Credential credential, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(credential);

        var url = connection.EnvironmentUrl ?? string.Empty;
        if (_known.TryGetValue(url, out var known))
            return known;

        try
        {
            using var dataverse = await _factory
                .ConnectAsync(new ResolvedProfileContext(null, connection, credential, ResolutionSource.Ephemeral), ct)
                .ConfigureAwait(false);

            if (!Guid.TryParse(dataverse.Client.EnvironmentId, out var id) || id == Guid.Empty)
                return null;

            _known[url] = id;
            return id;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "Could not read the environment id of '{EnvironmentUrl}' from Dataverse.", url);
            return null;
        }
    }
}
