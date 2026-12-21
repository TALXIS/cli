using System.Net;
using System.Text.Json.Nodes;
using TALXIS.CLI.Core.Abstractions;
using TALXIS.CLI.Core.Model;
using TALXIS.CLI.Platform.PowerPlatform.Control;
using Xunit;

namespace TALXIS.CLI.Tests.Config.Providers.PowerPlatform;

public sealed class SolutionSettingsBackendSaveTests
{
    private static readonly Connection TestConnection = new()
    {
        Id = "test",
        Provider = ProviderKind.Dataverse,
        EnvironmentUrl = "https://contoso.crm4.dynamics.com",
    };

    private static readonly Credential TestCredential = new()
    {
        Id = "cred",
        Kind = CredentialKind.InteractiveBrowser,
    };

    private static readonly Guid AppId = Guid.Parse("01b4f21b-4bf8-f111-a2cd-000d3aacccc7");

    private const string ThemeDefinition = """
    { "value": [ { "uniquename": "CustomThemeDefinition", "datatype": 1, "overridablelevel": 0, "isoverridable": true } ] }
    """;

    [Fact]
    public void ParseDefinition_ReadsTypeAndLevel()
    {
        var def = SolutionSettingsBackend.ParseDefinition("""
        { "value": [ { "uniquename": "LaunchNativeExperience", "datatype": 2, "overridablelevel": 2, "isoverridable": true } ] }
        """);

        Assert.NotNull(def);
        Assert.Equal("LaunchNativeExperience", def!.UniqueName);
        Assert.Equal(SettingDataType.Boolean, def.DataType);
        Assert.Equal(SettingOverridableLevel.AppOnly, def.OverridableLevel);
        Assert.True(def.IsOverridable);
    }

    [Fact]
    public void ParseDefinition_NoRows_ReturnsNull()
    {
        Assert.Null(SolutionSettingsBackend.ParseDefinition("""{ "value": [] }"""));
    }

    [Fact]
    public void EnsureLevelAllowed_AppOnlyWithoutApp_Throws()
    {
        var def = new SettingDefinitionInfo("X", SettingDataType.Boolean, SettingOverridableLevel.AppOnly, true);
        var ex = Assert.Throws<ArgumentException>(() => SolutionSettingsBackend.EnsureLevelAllowed(def, null));
        Assert.Contains("--app", ex.Message);
    }

    [Fact]
    public void EnsureLevelAllowed_OrganizationOnlyWithApp_Throws()
    {
        var def = new SettingDefinitionInfo("X", SettingDataType.Boolean, SettingOverridableLevel.OrganizationOnly, true);
        Assert.Throws<ArgumentException>(() => SolutionSettingsBackend.EnsureLevelAllowed(def, "myapp"));
    }

    [Fact]
    public void EnsureLevelAllowed_NotOverridable_Throws()
    {
        var def = new SettingDefinitionInfo("X", SettingDataType.String, SettingOverridableLevel.AppAndOrganization, false);
        Assert.Throws<ArgumentException>(() => SolutionSettingsBackend.EnsureLevelAllowed(def, null));
    }

    [Fact]
    public void ExtractErrorMessage_ReadsDataverseError()
    {
        var message = SolutionSettingsBackend.ExtractErrorMessage(
            """{"error":{"code":"0x81000069","message":"App with uniquename nosuchapp does not exist."}}""");
        Assert.Equal("App with uniquename nosuchapp does not exist.", message);
    }

    [Fact]
    public async Task TryUpdateAsync_KnownDefinition_PostsSaveSettingValue()
    {
        var requests = new List<(HttpMethod Method, string Url, string? Body)>();
        var backend = CreateBackend(requests, ThemeDefinition, HttpStatusCode.NoContent, string.Empty);

        var handled = await backend.TryUpdateAsync(
            TestConnection, TestCredential, Guid.NewGuid(), "CustomThemeDefinition", "talxis_theme", CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(2, requests.Count);
        Assert.DoesNotContain(requests, r => r.Url.Contains("PublishXml"));
        Assert.Contains("settingdefinitions", requests[0].Url);
        Assert.Contains("uniquename%20eq%20%27CustomThemeDefinition%27", requests[0].Url);
        Assert.Equal(HttpMethod.Post, requests[1].Method);
        Assert.EndsWith("/api/data/v9.2/SaveSettingValue", requests[1].Url);

        var body = JsonNode.Parse(requests[1].Body!)!;
        Assert.Equal("CustomThemeDefinition", (string?)body["SettingName"]);
        Assert.Equal("talxis_theme", (string?)body["Value"]);
        Assert.Null(body["AppUniqueName"]);
        Assert.Null(body["SolutionUniqueName"]);
    }

    [Fact]
    public async Task TrySaveAsync_WithAppAndSolution_SendsThemAndPublishesTheApp()
    {
        var requests = new List<(HttpMethod Method, string Url, string? Body)>();
        var backend = CreateBackend(requests, """
        { "value": [ { "uniquename": "EnableFormInsights", "datatype": 2, "overridablelevel": 0, "isoverridable": true } ] }
        """, HttpStatusCode.NoContent, string.Empty);

        var handled = await backend.TrySaveAsync(
            TestConnection, TestCredential, "enableforminsights", "1", "myapp", "MySolution", CancellationToken.None);

        Assert.True(handled);
        var body = JsonNode.Parse(requests[1].Body!)!;
        Assert.Equal("EnableFormInsights", (string?)body["SettingName"]);
        Assert.Equal("true", (string?)body["Value"]);
        Assert.Equal("myapp", (string?)body["AppUniqueName"]);
        Assert.Equal("MySolution", (string?)body["SolutionUniqueName"]);

        Assert.Equal(4, requests.Count);
        Assert.Contains("appmodules", requests[2].Url);
        Assert.Contains("uniquename%20eq%20%27myapp%27", requests[2].Url);
        Assert.EndsWith("/api/data/v9.2/PublishXml", requests[3].Url);
        var publishXml = (string?)JsonNode.Parse(requests[3].Body!)!["ParameterXml"];
        Assert.Contains($"<appmodule>{AppId:B}</appmodule>", publishXml);
    }

    [Fact]
    public void ParseAppModuleId_ReadsFirstRow()
    {
        Assert.Equal(AppId, SolutionSettingsBackend.ParseAppModuleId($$"""{ "value": [ { "appmoduleid": "{{AppId}}" } ] }"""));
        Assert.Null(SolutionSettingsBackend.ParseAppModuleId("""{ "value": [] }"""));
    }

    [Fact]
    public async Task TryUpdateAsync_UnknownSetting_ReturnsFalseWithoutPosting()
    {
        var requests = new List<(HttpMethod Method, string Url, string? Body)>();
        var backend = CreateBackend(requests, """{ "value": [] }""", HttpStatusCode.NoContent, string.Empty);

        var handled = await backend.TryUpdateAsync(
            TestConnection, TestCredential, Guid.NewGuid(), "NoSuchSetting", "1", CancellationToken.None);

        Assert.False(handled);
        Assert.Single(requests);
    }

    [Fact]
    public async Task TryUpdateAsync_ServerRejects_ThrowsWithDataverseMessage()
    {
        var requests = new List<(HttpMethod Method, string Url, string? Body)>();
        var backend = CreateBackend(requests, ThemeDefinition, HttpStatusCode.BadRequest,
            """{"error":{"code":"0x80040217","message":"The given solution unique name (nosuchsol) is not valid"}}""");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => backend.TryUpdateAsync(
            TestConnection, TestCredential, Guid.NewGuid(), "CustomThemeDefinition", "x", CancellationToken.None));
        Assert.Contains("nosuchsol", ex.Message);
    }

    private static SolutionSettingsBackend CreateBackend(
        List<(HttpMethod Method, string Url, string? Body)> requests,
        string definitionJson,
        HttpStatusCode saveStatus,
        string saveBody)
    {
        var http = new FakeHttpClientFactoryWrapper(request =>
        {
            var body = request.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            requests.Add((request.Method, request.RequestUri!.AbsoluteUri, body));

            if (request.Method == HttpMethod.Get && request.RequestUri.AbsolutePath.EndsWith("/appmodules"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent($$"""{ "value": [ { "appmoduleid": "{{AppId}}" } ] }"""),
                };
            }

            if (request.Method == HttpMethod.Post && request.RequestUri.AbsolutePath.EndsWith("/PublishXml"))
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return request.Method == HttpMethod.Get
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(definitionJson) }
                : new HttpResponseMessage(saveStatus) { Content = new StringContent(saveBody) };
        });

        return new SolutionSettingsBackend(new FakeAccessTokenService(), http);
    }

    private sealed class FakeAccessTokenService : IAccessTokenService
    {
        public Task<string> AcquireForResourceAsync(Connection connection, Credential credential, Uri resourceUri, CancellationToken ct)
            => Task.FromResult("fake-token");
    }

    private sealed class FakeHttpClientFactoryWrapper(Func<HttpRequestMessage, HttpResponseMessage> handler) : IHttpClientFactoryWrapper
    {
        public HttpClient Create() => new(new FakeHttpMessageHandler(handler));
    }

    private sealed class FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(handler(request));
    }
}
