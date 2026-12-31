using System.IO.Compression;
using System.Text;
using Microsoft.Extensions.Logging;
using TALXIS.CLI.Core.Contracts.Dataverse;
using TALXIS.CLI.Core.Platforms.PowerPlatform;

namespace TALXIS.CLI.Tests.Environment.Package;

/// <summary>A deployable package in a temporary folder: one solution, plus the settings files a test adds.</summary>
internal sealed class TestPackage : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("txc-package-settings-").FullName;

    public string ZipPath => Path.Combine(_root, "Test.pdpkg.zip");
    public string DllPath => Path.Combine(_root, "Test.dll");

    public TestPackage(char separator = '/', params (string Path, string Json)[] settings)
    {
        var files = new List<(string Path, byte[] Content)>
        {
            ("PkgAssets/Logic.zip", Zip(
                ("solution.xml", "<ImportExportXml><SolutionManifest><UniqueName>Logic</UniqueName></SolutionManifest></ImportExportXml>"),
                ("customizations.xml", """
                    <ImportExportXml><connectionreferences>
                      <connectionreference connectionreferencelogicalname="lab_food"><connectorid>/providers/Microsoft.PowerApps/apis/lab_foodconnector</connectorid></connectionreference>
                      <connectionreference connectionreferencelogicalname="lab_dataverse"><connectorid>/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps</connectorid></connectionreference>
                    </connectionreferences></ImportExportXml>
                    """),
                ("environmentvariabledefinitions/lab_url/environmentvariabledefinition.xml", "<environmentvariabledefinition schemaname=\"lab_url\" />"))),
            ("PkgAssets/Data.zip", Zip(("data.xml", "<entities />"))),
        };
        files.AddRange(settings.Select(s => (s.Path, Encoding.UTF8.GetBytes(s.Json))));

        File.WriteAllBytes(DllPath, []);
        using var archive = ZipFile.Open(ZipPath, ZipArchiveMode.Create);
        foreach (var (path, content) in files)
        {
            using (var stream = archive.CreateEntry(path.Replace('/', separator)).Open())
                stream.Write(content);

            var file = Path.Combine(_root, path.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, content);
        }
    }

    public string Write(string name, string json)
    {
        var path = Path.Combine(_root, name);
        File.WriteAllText(path, json);
        return path;
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static byte[] Zip(params (string Name, string Content)[] entries)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write(content);
            }
        }

        return buffer.ToArray();
    }
}

/// <summary>
/// An environment with connections and connection references. Creating is idempotent by connector and
/// display name, like the platform service.
/// </summary>
internal sealed class FakeEnvironment : IConnectorResolver, IConnectionService, IConnectionReferenceService
{
    public const string FoodApiId = "shared_lab-5ffood-5f12ab";
    public const string DataverseApiId = "shared_commondataserviceforapps";

    public List<ConnectionSummary> Connections { get; } = [];
    public List<ConnectionReferenceRecord> References { get; } = [];
    public List<ConnectionCreateOptions> Created { get; } = [];
    public List<(string Reference, string? ConnectionId)> Bound { get; } = [];
    public ConnectionCreateOutcome? CreateOutcome { get; set; }
    public bool HasFoodConnector { get; set; } = true;

    public string AddConnection(string id, string apiId, string name, string status = "Connected")
    {
        Connections.Add(new ConnectionSummary(id, apiId, name, status, null, "User", "someone@contoso.com", null));
        return id;
    }

    public void AddReference(string name, string apiId, string? connectionId, string bindingStatus)
        => References.Add(new ConnectionReferenceRecord(Guid.NewGuid(), name, name, apiId, connectionId, bindingStatus, null, true, null));

    public Task<ResolvedConnectorInfo> ResolveAsync(string? profileName, string connector, CancellationToken ct) => connector switch
    {
        "lab_foodconnector" when HasFoodConnector => Task.FromResult(new ResolvedConnectorInfo(FoodApiId, connector, "Food", true, Guid.NewGuid())),
        DataverseApiId => Task.FromResult(new ResolvedConnectorInfo(DataverseApiId, connector, "Microsoft Dataverse", false, null)),
        _ => throw new ConnectorNotFoundException(connector),
    };

    Task<IReadOnlyList<ConnectionSummary>> IConnectionReader.ListAsync(string? profileName, string? connector, string? filter, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<ConnectionSummary>>(Connections);

    Task<ConnectionSummary> IConnectionReader.GetAsync(string? profileName, string? connector, string connectionId, CancellationToken ct)
        => Task.FromResult(Connections.FirstOrDefault(c => c.ConnectionId == connectionId && c.ApiId == connector)
            ?? throw new ConnectionNotFoundException(connectionId, connector));

    Task<ConnectionCreateOutcome> IConnectionService.CreateAsync(string? profileName, ConnectionCreateOptions options, CancellationToken ct)
    {
        Created.Add(options);
        if (CreateOutcome is not null)
            return Task.FromResult(CreateOutcome);

        var existing = Connections.FirstOrDefault(c => c.ApiId == options.Connector && c.DisplayName == options.DisplayName);
        var id = existing?.ConnectionId ?? AddConnection($"new-{Created.Count}", options.Connector, options.DisplayName);
        return Task.FromResult(new ConnectionCreateOutcome(
            existing is null ? ConnectionOutcomeStatus.Created : options.Parameters.Count > 0 ? ConnectionOutcomeStatus.Updated : ConnectionOutcomeStatus.Unchanged,
            id, options.Connector, options.DisplayName, "Connected", null, null));
    }

    Task<IReadOnlyList<ConnectionReferenceRecord>> IConnectionReferenceService.ListAsync(string? profileName, ConnectionReferenceListOptions options, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<ConnectionReferenceRecord>>(References.Where(r => r.LogicalName.Contains(options.Filter!, StringComparison.OrdinalIgnoreCase)).ToList());

    Task<ConnectionReferenceOutcome> IConnectionReferenceService.UpdateAsync(string? profileName, string logicalName, string? connectionId, string? displayName, CancellationToken ct)
    {
        var reference = References.Single(r => r.LogicalName == logicalName);
        if (reference.ConnectionId == connectionId)
            return Task.FromResult(new ConnectionReferenceOutcome(ConnectionOutcomeStatus.Unchanged, reference));

        Bound.Add((logicalName, connectionId));
        return Task.FromResult(new ConnectionReferenceOutcome(ConnectionOutcomeStatus.Updated, reference with { ConnectionId = connectionId }));
    }

    Task<ConnectionTestOutcome> IConnectionService.TestAsync(string? profileName, string? connector, string connectionId, CancellationToken ct) => throw new NotSupportedException();
    Task IConnectionService.DeleteAsync(string? profileName, string? connector, string connectionId, CancellationToken ct) => throw new NotSupportedException();
    Task<ConnectionReferenceRecord> IConnectionReferenceService.GetAsync(string? profileName, string logicalName, CancellationToken ct) => throw new NotSupportedException();
    Task<ConnectionReferenceOutcome> IConnectionReferenceService.CreateAsync(string? profileName, ConnectionReferenceCreateOptions options, CancellationToken ct) => throw new NotSupportedException();
    Task IConnectionReferenceService.DeleteAsync(string? profileName, string logicalName, CancellationToken ct) => throw new NotSupportedException();
}

internal sealed class RecordingLogger<T> : ILogger<T>
{
    public List<string> Messages { get; } = [];
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        => Messages.Add(formatter(state, exception));
}
