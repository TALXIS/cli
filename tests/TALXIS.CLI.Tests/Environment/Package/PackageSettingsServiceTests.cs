using System.Text;
using System.Text.Json;
using TALXIS.CLI.Core.Contracts.Dataverse;
using TALXIS.CLI.Core.Platforms.PowerPlatform;
using TALXIS.CLI.Platform.Dataverse.Application.Services;
using TALXIS.CLI.Tests.Deployment;
using Xunit;

namespace TALXIS.CLI.Tests.Environment.Package;

/// <summary>What a package import with deployment settings reads, creates, hands over and refuses.</summary>
public class PackageSettingsServiceTests
{
    private const string Settings = """
        {
          "EnvironmentVariables": [ { "SchemaName": "lab_url", "Value": "${HOOK}" } ],
          "ConnectionReferences": [
            { "LogicalName": "lab_food" },
            { "LogicalName": "lab_dataverse", "Connection": { "DisplayName": "Deploy", "AuthMethod": "ServicePrincipalOauth",
                "Parameters": { "token:clientId": "${APP}", "token:clientSecret": "${SECRET}" } } }
          ]
        }
        """;

    private static readonly (string, string)[] AllVariables = [("HOOK", "https://hook/?a=b|c"), ("APP", "app-1"), ("SECRET", "s3cret")];

    private readonly FakeEnvironment _environment = new();
    private readonly RecordingLogger<PackageSettingsService> _log = new();

    private PackageSettingsService Service(params (string, string)[] variables)
        => new(_environment, _environment, _environment, new Variables(variables), _log);

    private static PackageImportRequest Request(string path, string? name = null, string? file = null, string? settings = null)
        => new(null, path, settings, null, false, false, null, null, null, file, name);

    private async Task<IReadOnlyList<BoundPackageReference>> EnsureAsync(string json, params (string, string)[] variables)
    {
        using var package = new TestPackage('/', ("PkgAssets/DeploymentSettings/test.json", json));
        var service = Service(variables);
        return await service.EnsureConnectionsAsync(null, service.Load(Request(package.ZipPath, "test"))!, CancellationToken.None);
    }

    [Fact]
    public void WithoutSettings_NothingIsPlanned()
    {
        using var package = new TestPackage();
        Assert.Null(Service().Load(Request(package.ZipPath)));
    }

    [Theory]
    [InlineData('/')]
    [InlineData('\\')]
    public void SettingsInThePackage_AreFoundByName(char separator)
    {
        using var package = new TestPackage(separator, ("PkgAssets/DeploymentSettings/Test.json", Settings), ("PkgAssets/DeploymentSettings/dev.json", "{}"));

        foreach (var path in new[] { package.ZipPath, package.DllPath })
        {
            var plan = Service(AllVariables).Load(Request(path, "test"))!;
            Assert.Equal("Logic", Assert.Single(plan.Solutions).UniqueName);
            Assert.Equal(["lab_food", "lab_dataverse"], plan.References.Select(r => r.LogicalName));
            Assert.Equal("https://hook/?a=b|c", Assert.Single(plan.Variables).Value);
            Assert.Empty(plan.Warnings);
        }
    }

    [Fact]
    public void AnUnknownName_ListsWhatThereIs()
    {
        using var package = new TestPackage('/', ("PkgAssets/DeploymentSettings/dev.json", "{}"), ("PkgAssets/DeploymentSettings/test.json", "{}"));
        var ex = Assert.Throws<ArgumentException>(() => Service().Load(Request(package.ZipPath, "prod")));
        Assert.Contains("It has: dev, test.", ex.Message);
    }

    [Fact]
    public void AFileOnDisk_IsReadInstead()
    {
        using var package = new TestPackage();
        var plan = Service(AllVariables).Load(Request(package.ZipPath, file: package.Write("mine.json", Settings)))!;
        Assert.Equal(2, plan.References.Count);
    }

    [Theory]
    [InlineData("{ nope", "not valid JSON")]
    [InlineData("""{"ConnectionReferences":[{"LogicalName":"lab_food"},{"LogicalName":"LAB_FOOD"}]}""", "more than once")]
    [InlineData("""{"ConnectionReferences":[{"LogicalName":"lab_food","ConnectionId":"c1","Connection":{}}]}""", "both a 'ConnectionId' and a 'Connection'")]
    [InlineData("""{"ConnectionReferences":[{"LogicalName":"lab_food","ConnectionId":"${NOT_SET}"}]}""", "NOT_SET")]
    public void ContradictorySettings_AreValidationErrors(string json, string expected)
    {
        using var package = new TestPackage('/', ("PkgAssets/DeploymentSettings/test.json", json));
        var ex = Assert.Throws<ArgumentException>(() => Service().Load(Request(package.ZipPath, "test")));
        Assert.Contains(expected, ex.Message);
    }

    [Fact]
    public void SettingsForTheSameSolutionInTheSettingsString_AreRefused()
    {
        using var package = new TestPackage('/', ("PkgAssets/DeploymentSettings/test.json", Settings));
        var ex = Assert.Throws<ArgumentException>(() => Service(AllVariables).Load(Request(package.ZipPath, "test", settings: "a=b|logic_deploymentsettings=eyJ9")));
        Assert.Contains("Logic_DeploymentSettings", ex.Message);
    }

    [Fact]
    public void EntriesThatMatchNothing_AndValuesThatAreNotSet_AreWarnings()
    {
        using var package = new TestPackage('/', ("PkgAssets/DeploymentSettings/test.json", """
            {"EnvironmentVariables":[{"SchemaName":"lab_url","Value":"${HOOK}"},{"SchemaName":"lab_typo","Value":"x"}],
             "ConnectionReferences":[{"LogicalName":"lab_gone"}]}
            """));

        var plan = Service().Load(Request(package.ZipPath, "test"))!;

        Assert.Empty(plan.References);
        Assert.Empty(plan.Variables);
        Assert.Collection(plan.Warnings,
            w => Assert.Contains("lab_gone", w),
            w => Assert.Contains("keeps its value in the environment: HOOK", w),
            w => Assert.Contains("lab_typo", w));
    }

    [Fact]
    public async Task ANewEnvironment_GetsItsConnections_AndASecondDeploymentReusesThem()
    {
        var first = await EnsureAsync(Settings, AllVariables);

        Assert.Equal(["lab_food", "Deploy"], _environment.Created.Select(c => c.DisplayName));
        Assert.Equal("ServicePrincipalOauth", _environment.Created[1].AuthMethod);
        Assert.Equal("s3cret", _environment.Created[1].Parameters["token:clientSecret"]);

        foreach (var reference in first)
            _environment.AddReference(reference.LogicalName, reference.ApiId, reference.ConnectionId, ConnectionBindingStatus.Bound);
        var second = await EnsureAsync(Settings, AllVariables);

        Assert.Equal(first, second);
        Assert.Equal(2, _environment.Connections.Count);
        Assert.DoesNotContain(_log.Messages, m => m.Contains("s3cret") || m.Contains("hook/"));
    }

    [Fact]
    public async Task AWorkingConnection_IsKept_WhoeverItBelongsTo()
    {
        _environment.AddReference("lab_food", FakeEnvironment.FoodApiId, _environment.AddConnection("theirs", FakeEnvironment.FoodApiId, "Food by Ann"), ConnectionBindingStatus.Bound);
        _environment.AddReference("lab_dataverse", FakeEnvironment.DataverseApiId, _environment.AddConnection("ann", FakeEnvironment.DataverseApiId, "Ann"), ConnectionBindingStatus.Bound);

        var bound = await EnsureAsync(Settings, AllVariables);

        Assert.Equal(["theirs", "ann"], bound.Select(b => b.ConnectionId));
        Assert.Empty(_environment.Created);
    }

    [Fact]
    public async Task ItsOwnConnection_GetsARenewedSecret_OnlyWhenThereIsOne()
    {
        _environment.AddReference("lab_dataverse", FakeEnvironment.DataverseApiId, _environment.AddConnection("ours", FakeEnvironment.DataverseApiId, "Deploy"), ConnectionBindingStatus.Bound);
        const string json = """{"ConnectionReferences":[{"LogicalName":"lab_dataverse","Connection":{"DisplayName":"Deploy","Parameters":{"token:clientSecret":"${SECRET}"}}}]}""";

        Assert.Equal("ours", Assert.Single(await EnsureAsync(json)).ConnectionId);
        Assert.Empty(_environment.Created);

        Assert.Equal("ours", Assert.Single(await EnsureAsync(json, ("SECRET", "renewed"))).ConnectionId);
        Assert.True(Assert.Single(_environment.Created).RefreshCredentials);
    }

    [Theory]
    [InlineData(ConnectionBindingStatus.Unbound)]
    [InlineData(ConnectionBindingStatus.Broken)]
    [InlineData(ConnectionBindingStatus.Unknown)]
    public async Task AReferenceThatDoesNotWork_GetsAConnection(string status)
    {
        _environment.AddReference("lab_food", FakeEnvironment.FoodApiId, "old", status);
        var bound = await EnsureAsync("""{"ConnectionReferences":[{"LogicalName":"lab_food"}]}""");
        Assert.Equal("new-1", Assert.Single(bound).ConnectionId);
    }

    [Fact]
    public async Task ANamedConnection_HasToExistAndWork()
    {
        const string json = """{"ConnectionReferences":[{"LogicalName":"lab_food","ConnectionId":"c1"}]}""";
        await Assert.ThrowsAsync<ConnectionNotFoundException>(() => EnsureAsync(json));

        _environment.AddConnection("c1", FakeEnvironment.FoodApiId, "Food", status: "Error");
        Assert.Contains("not connected", (await Assert.ThrowsAsync<ArgumentException>(() => EnsureAsync(json))).Message);

        _environment.Connections.Clear();
        _environment.AddConnection("c1", FakeEnvironment.FoodApiId, "Food");
        Assert.Equal("c1", Assert.Single(await EnsureAsync(json)).ConnectionId);
        Assert.Empty(_environment.Created);
    }

    [Fact]
    public async Task EveryProblem_IsReportedAtOnce()
    {
        _environment.HasFoodConnector = false;
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => EnsureAsync(Settings, ("APP", "app-1")));

        Assert.Contains("lab_foodconnector", ex.Message);
        Assert.Contains("creating one needs SECRET", ex.Message);
        Assert.Empty(_environment.Created);
    }

    [Theory]
    [InlineData(ConnectionOutcomeStatus.ConsentRequired, "needs a person to sign in, once: https://consent")]
    [InlineData(ConnectionOutcomeStatus.Failed, "Could not create the connection of 'lab_food': bad secret")]
    public async Task AConnectionThatIsNotUsable_StopsTheImport(ConnectionOutcomeStatus status, string expected)
    {
        _environment.CreateOutcome = new(status, "c", FakeEnvironment.FoodApiId, "lab_food", "Error", "https://consent", "bad secret");
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => EnsureAsync("""{"ConnectionReferences":[{"LogicalName":"lab_food"}]}"""));
        Assert.Contains(expected, ex.Message);
    }

    [Fact]
    public async Task PackageDeployerGetsTheStandardFormat_WithoutTheSignIn()
    {
        using var package = new TestPackage('/', ("PkgAssets/DeploymentSettings/test.json", Settings));
        var service = Service(AllVariables);
        var plan = service.Load(Request(package.ZipPath, "test"))!;
        var bound = await service.EnsureConnectionsAsync(null, plan, CancellationToken.None);

        var parts = PackageSettingsPlanner.AddToRuntimeSettings("Mode=x", plan, bound)!.Split('|');

        Assert.Equal(2, parts.Length);
        Assert.Equal("Mode=x", parts[0]);
        var (key, value) = (parts[1].Split('=', 2)[0], parts[1].Split('=', 2)[1]);
        Assert.Equal("Logic_DeploymentSettings", key);

        var json = Encoding.UTF8.GetString(Convert.FromBase64String(value));
        Assert.DoesNotContain("s3cret", json);
        using var document = JsonDocument.Parse(json);
        Assert.Equal("https://hook/?a=b|c", document.RootElement.GetProperty("EnvironmentVariables")[0].GetProperty("Value").GetString());
        var food = document.RootElement.GetProperty("ConnectionReferences")[0];
        Assert.Equal("new-1", food.GetProperty("ConnectionId").GetString());
        Assert.Equal("/providers/Microsoft.PowerApps/apis/" + FakeEnvironment.FoodApiId, food.GetProperty("ConnectorId").GetString());
    }

    [Fact]
    public async Task AfterTheImport_OnlyWhatWasLeftOutIsBound()
    {
        _environment.AddReference("lab_food", FakeEnvironment.FoodApiId, "c1", ConnectionBindingStatus.Bound);
        _environment.AddReference("lab_dataverse", FakeEnvironment.DataverseApiId, null, ConnectionBindingStatus.Unbound);

        await Service().AssignRemainingAsync(null, new PackageSettingsPlan([], [], [], []),
            [new("lab_food", FakeEnvironment.FoodApiId, "c1"), new("lab_dataverse", FakeEnvironment.DataverseApiId, "c2")], CancellationToken.None);

        Assert.Equal([("lab_dataverse", "c2")], _environment.Bound);
    }
}
