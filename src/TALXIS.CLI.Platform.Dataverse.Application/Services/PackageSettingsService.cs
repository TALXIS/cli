using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TALXIS.CLI.Core.Contracts.Dataverse;
using TALXIS.CLI.Core.Deployment;
using TALXIS.CLI.Core.Platforms.PowerPlatform;
using TALXIS.CLI.Core.Resolution;
using TALXIS.CLI.Platform.Dataverse.Application.Sdk;
using TALXIS.CLI.Platform.Dataverse.Runtime;

namespace TALXIS.CLI.Platform.Dataverse.Application.Services;

/// <summary>
/// Applies deployment settings around a package import: finds or creates the connections before
/// it, and afterwards assigns what Package Deployer left out. It does that for a solution whose
/// version the environment already has, because it skips such a solution with its settings.
/// </summary>
internal sealed class PackageSettingsService
{
    private readonly IConnectorResolver _connectors;
    private readonly IConnectionService _connections;
    private readonly IConnectionReferenceService _references;
    private readonly IEnvironmentReader _environment;
    private readonly ILogger _logger;

    public PackageSettingsService(
        IConnectorResolver connectors,
        IConnectionService connections,
        IConnectionReferenceService references,
        IEnvironmentReader environment,
        ILogger<PackageSettingsService>? logger = null)
    {
        _connectors = connectors ?? throw new ArgumentNullException(nameof(connectors));
        _connections = connections ?? throw new ArgumentNullException(nameof(connections));
        _references = references ?? throw new ArgumentNullException(nameof(references));
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        _logger = logger ?? NullLogger<PackageSettingsService>.Instance;
    }

    /// <summary>Reads the settings the request names; null when it names none. Makes no call to the environment.</summary>
    /// <exception cref="ArgumentException">The settings can't be found or read.</exception>
    public PackageSettingsPlan? Load(PackageImportRequest request)
    {
        var hasFile = !string.IsNullOrWhiteSpace(request.SettingsFile);
        var hasName = !string.IsNullOrWhiteSpace(request.SettingsName);
        if (!hasFile && !hasName)
            return null;
        if (hasFile && hasName)
            throw new ArgumentException("Deployment settings come from a file or from the package, not both.");

        DeploymentSettings settings;
        try
        {
            settings = hasFile
                ? DeploymentSettingsFile.Load(Path.GetFullPath(request.SettingsFile!))
                : DeploymentSettingsFile.Parse(DeployablePackageReader.ReadSettings(request.PackagePath, request.SettingsName!));
        }
        catch (Exception ex) when (ex is FileNotFoundException or InvalidDataException)
        {
            throw new ArgumentException(ex.Message, ex);
        }

        var plan = PackageSettingsPlanner.Plan(settings, DeployablePackageReader.ReadSolutions(request.PackagePath), _environment);
        PackageSettingsPlanner.RejectConflict(request.Settings, plan);
        foreach (var warning in plan.Warnings)
            _logger.LogWarning("{Warning}", warning);

        return plan;
    }

    /// <summary>
    /// The connection of every reference in the plan. Reports everything that is wrong at once, so
    /// a pipeline doesn't have to run once per mistake.
    /// </summary>
    /// <exception cref="ArgumentException">A connection can't be found or created.</exception>
    public async Task<IReadOnlyList<BoundPackageReference>> EnsureConnectionsAsync(
        string? profileName, PackageSettingsPlan plan, CancellationToken ct)
    {
        var bound = new List<BoundPackageReference>();
        var problems = new List<ArgumentException>();
        foreach (var reference in plan.References)
        {
            try
            {
                bound.Add(await EnsureConnectionAsync(profileName, reference, ct).ConfigureAwait(false));
            }
            catch (ArgumentException ex)
            {
                problems.Add(ex);
            }
        }

        return problems.Count switch
        {
            0 => bound,
            1 => throw problems[0],
            _ => throw new ArgumentException(string.Join(" ", problems.Select(p => p.Message))),
        };
    }

    /// <summary>Assigns the connections and values the environment doesn't have after the import.</summary>
    public async Task AssignRemainingAsync(
        string? profileName, PackageSettingsPlan plan, IReadOnlyList<BoundPackageReference> bound, CancellationToken ct)
    {
        foreach (var reference in bound)
        {
            var outcome = await _references
                .UpdateAsync(profileName, reference.LogicalName, reference.ConnectionId, displayName: null, ct)
                .ConfigureAwait(false);
            if (outcome.Status == ConnectionOutcomeStatus.Updated)
                _logger.LogInformation("Bound {Reference} to connection {ConnectionId}; the import had left it out.", reference.LogicalName, reference.ConnectionId);
        }

        if (plan.Variables.Count == 0)
            return;

        using var dataverse = await DataverseCommandBridge.ConnectAsync(profileName, ct).ConfigureAwait(false);
        foreach (var variable in plan.Variables)
        {
            if (await EnvironmentVariableManager.SetAsync(dataverse.Client, variable.SchemaName, variable.Value, ct).ConfigureAwait(false))
                _logger.LogInformation("Set the value of {Variable}; the import had left it out.", variable.SchemaName);
        }
    }

    private async Task<BoundPackageReference> EnsureConnectionAsync(
        string? profileName, PlannedPackageReference reference, CancellationToken ct)
    {
        ResolvedConnectorInfo connector;
        try
        {
            connector = await _connectors.ResolveAsync(profileName, reference.Connector, ct).ConfigureAwait(false);
        }
        catch (ConnectorNotFoundException)
        {
            throw new ArgumentException(
                $"The connector '{reference.Connector}' of '{reference.LogicalName}' is not in this environment. " +
                "Import the solution with a custom connector on its own, before the package that uses it.");
        }

        if (reference.ConnectionId is not null)
        {
            var named = await _connections.GetAsync(profileName, connector.ApiId, reference.ConnectionId, ct).ConfigureAwait(false);
            if (!ConnectionStatusCodes.IsConnected(named.ConnectionStatus))
                throw new ArgumentException($"The connection {reference.ConnectionId} of '{reference.LogicalName}' is not connected: {named.StatusMessage ?? named.ConnectionStatus}");

            _logger.LogInformation("{Reference}: uses connection {ConnectionId}, as set.", reference.LogicalName, named.ConnectionId);
            return new BoundPackageReference(reference.LogicalName, connector.ApiId, named.ConnectionId);
        }

        // A reference that works stays as it is, whoever the connection belongs to.
        var current = await FindReferenceAsync(profileName, reference.LogicalName, ct).ConfigureAwait(false);
        var sameConnector = string.Equals(current?.ApiId, connector.ApiId, StringComparison.OrdinalIgnoreCase);
        if (current?.BindingStatus == ConnectionBindingStatus.Bound && sameConnector
            && !await IsOursToRefreshAsync(profileName, reference, connector.ApiId, current.ConnectionId!, ct).ConfigureAwait(false))
        {
            _logger.LogInformation("{Reference}: keeps connection {ConnectionId}.", reference.LogicalName, current.ConnectionId);
            return new BoundPackageReference(reference.LogicalName, connector.ApiId, current.ConnectionId!);
        }

        if (current?.BindingStatus == ConnectionBindingStatus.Unknown)
        {
            _logger.LogWarning(
                "{Reference}: connection {ConnectionId} was deleted or is not shared with you, so it gets another one.",
                reference.LogicalName, current.ConnectionId);
        }

        return await CreateConnectionAsync(profileName, reference, connector, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// True when the bound connection is the one these settings create and its credentials are at
    /// hand. Writing them again is how a renewed secret reaches it.
    /// </summary>
    private async Task<bool> IsOursToRefreshAsync(
        string? profileName, PlannedPackageReference reference, string apiId, string connectionId, CancellationToken ct)
    {
        if (reference.Parameters.Count == 0 || reference.MissingVariables.Count > 0)
            return false;

        var connection = await _connections.GetAsync(profileName, apiId, connectionId, ct).ConfigureAwait(false);
        return string.Equals(connection.DisplayName, reference.ConnectionName, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<BoundPackageReference> CreateConnectionAsync(
        string? profileName, PlannedPackageReference reference, ResolvedConnectorInfo connector, CancellationToken ct)
    {
        if (reference.MissingVariables.Count > 0)
        {
            throw new ArgumentException(
                $"'{reference.LogicalName}' has no connection yet, and creating one needs " +
                $"{string.Join(", ", reference.MissingVariables)}, which is not set.");
        }

        ConnectionCreateOutcome outcome;
        try
        {
            outcome = await _connections.CreateAsync(
                profileName,
                new ConnectionCreateOptions(
                    connector.ApiId, reference.ConnectionName, reference.AuthMethod, reference.Parameters,
                    AttemptConsent: true, RefreshCredentials: true),
                ct).ConfigureAwait(false);
        }
        catch (ArgumentException ex)
        {
            throw new ArgumentException($"Could not create the connection of '{reference.LogicalName}': {ex.Message}", ex);
        }

        switch (outcome.Status)
        {
            case ConnectionOutcomeStatus.Created or ConnectionOutcomeStatus.Updated or ConnectionOutcomeStatus.Unchanged:
                _logger.LogInformation("{Reference}: connection {ConnectionId} {Status}.",
                    reference.LogicalName, outcome.ConnectionId, outcome.Status.ToKebabCase());
                return new BoundPackageReference(reference.LogicalName, connector.ApiId, outcome.ConnectionId);

            case ConnectionOutcomeStatus.ConsentRequired:
                throw new ArgumentException(
                    $"The connection of '{reference.LogicalName}' needs a person to sign in, once: {outcome.ConsentLink ?? outcome.Message}");

            default:
                throw new ArgumentException($"Could not create the connection of '{reference.LogicalName}': {outcome.Message}");
        }
    }

    private async Task<ConnectionReferenceRecord?> FindReferenceAsync(string? profileName, string logicalName, CancellationToken ct)
        => (await _references.ListAsync(
                profileName,
                new ConnectionReferenceListOptions(Solution: null, Connector: null, ConnectionId: null, UnboundOnly: false, Filter: logicalName),
                ct).ConfigureAwait(false))
            .FirstOrDefault(r => string.Equals(r.LogicalName, logicalName, StringComparison.OrdinalIgnoreCase));
}
