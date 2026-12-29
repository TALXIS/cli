using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using TALXIS.CLI.Core.Abstractions;
using TALXIS.CLI.Core.Model;
using TALXIS.CLI.Core.Platforms.PowerPlatform;

namespace TALXIS.CLI.Platform.PowerPlatform.Control;

/// <summary>
/// Backend for Dataverse solution-based settings (Setting definitions).
/// Uses the <c>RetrieveSettingList()</c> Web API function to list
/// environment-level settings and the <c>SaveSettingValue</c> action to
/// write organization-level or app-level values.
/// </summary>
internal sealed class SolutionSettingsBackend : ISettingsBackend
{
    private const string RetrieveSettingListPath = "api/data/v9.2/RetrieveSettingList()";
    private const string SettingDefinitionsPath = "api/data/v9.2/settingdefinitions";
    private const string SaveSettingValuePath = "api/data/v9.2/SaveSettingValue";
    private const string AppModulesPath = "api/data/v9.2/appmodules";
    private const string PublishXmlPath = "api/data/v9.2/PublishXml";

    private readonly IAccessTokenService _tokens;
    private readonly IHttpClientFactoryWrapper _httpFactory;

    public SolutionSettingsBackend(
        IAccessTokenService tokens,
        IHttpClientFactoryWrapper? httpFactory = null)
    {
        _tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
        _httpFactory = httpFactory ?? DefaultHttpClientFactoryWrapper.Instance;
    }

    public async Task<IReadOnlyList<EnvironmentSetting>> ListAsync(
        Connection connection, Credential credential, Guid environmentId, CancellationToken ct)
    {
        var envUri = GetEnvironmentUri(connection);
        var token = await _tokens.AcquireForResourceAsync(connection, credential, envUri, ct)
            .ConfigureAwait(false);

        using var http = _httpFactory.Create();
        var url = new Uri(envUri, RetrieveSettingListPath);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct)
            .ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                $"RetrieveSettingList() failed ({(int)response.StatusCode}): {Truncate(body, 500)}");

        return ParseSettingList(body);
    }

    public Task<bool> TryUpdateAsync(
        Connection connection, Credential credential, Guid environmentId,
        string settingName, string value, CancellationToken ct)
        => TrySaveAsync(connection, credential, settingName, value, appUniqueName: null, solutionUniqueName: null, ct);

    /// <summary>
    /// Writes an organization-level (or, with <paramref name="appUniqueName"/>, app-level) value
    /// through the <c>SaveSettingValue</c> action, which creates or updates the
    /// <c>organizationsetting</c> / <c>appsetting</c> row. Returns <c>false</c> when no
    /// setting definition has this name.
    /// </summary>
    public async Task<bool> TrySaveAsync(
        Connection connection, Credential credential,
        string settingName, string value,
        string? appUniqueName, string? solutionUniqueName, CancellationToken ct)
    {
        var envUri = GetEnvironmentUri(connection);
        var token = await _tokens.AcquireForResourceAsync(connection, credential, envUri, ct)
            .ConfigureAwait(false);

        using var http = _httpFactory.Create();

        var definition = await GetDefinitionAsync(http, envUri, token, settingName, ct).ConfigureAwait(false);
        if (definition is null) return false;

        EnsureLevelAllowed(definition, appUniqueName);
        var normalized = SettingValueNormalizer.Normalize(definition.UniqueName, definition.DataType, value);

        var payload = new JsonObject
        {
            ["SettingName"] = definition.UniqueName,
            ["Value"] = normalized,
        };
        if (!string.IsNullOrWhiteSpace(appUniqueName)) payload["AppUniqueName"] = appUniqueName;
        if (!string.IsNullOrWhiteSpace(solutionUniqueName)) payload["SolutionUniqueName"] = solutionUniqueName;

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(envUri, SaveSettingValuePath));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");

        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            throw new InvalidOperationException(
                $"Setting '{definition.UniqueName}' could not be saved ({(int)response.StatusCode}): {ExtractErrorMessage(body)}");
        }

        // An app-level value is saved as an unpublished appsetting and has no effect until the app is published.
        if (!string.IsNullOrWhiteSpace(appUniqueName))
        {
            await PublishAppAsync(http, envUri, token, appUniqueName, ct).ConfigureAwait(false);
        }

        return true;
    }

    private static async Task PublishAppAsync(
        HttpClient http, Uri envUri, string token, string appUniqueName, CancellationToken ct)
    {
        var filter = Uri.EscapeDataString($"uniquename eq '{appUniqueName.Replace("'", "''")}'");
        using var lookup = new HttpRequestMessage(HttpMethod.Get,
            new Uri(envUri, $"{AppModulesPath}?$select=appmoduleid&$filter={filter}"));
        lookup.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        lookup.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var lookupResponse = await http.SendAsync(lookup, HttpCompletionOption.ResponseContentRead, ct)
            .ConfigureAwait(false);
        var lookupBody = await lookupResponse.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        if (!lookupResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Looking up app '{appUniqueName}' failed ({(int)lookupResponse.StatusCode}): {ExtractErrorMessage(lookupBody)}");
        }

        var appId = ParseAppModuleId(lookupBody)
            ?? throw new InvalidOperationException($"App '{appUniqueName}' was not found, so it could not be published.");

        var payload = new JsonObject
        {
            ["ParameterXml"] = $"<importexportxml><appmodules><appmodule>{appId:B}</appmodule></appmodules></importexportxml>",
        };
        using var publish = new HttpRequestMessage(HttpMethod.Post, new Uri(envUri, PublishXmlPath));
        publish.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        publish.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        publish.Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");

        using var publishResponse = await http.SendAsync(publish, HttpCompletionOption.ResponseContentRead, ct)
            .ConfigureAwait(false);
        if (!publishResponse.IsSuccessStatusCode)
        {
            var body = await publishResponse.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            throw new InvalidOperationException(
                $"The value was saved, but publishing app '{appUniqueName}' failed ({(int)publishResponse.StatusCode}): {ExtractErrorMessage(body)}");
        }
    }

    internal static Guid? ParseAppModuleId(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("value", out var rows)
            || rows.ValueKind != JsonValueKind.Array
            || rows.GetArrayLength() == 0)
        {
            return null;
        }

        return rows[0].TryGetProperty("appmoduleid", out var id) && Guid.TryParse(id.GetString(), out var guid)
            ? guid
            : null;
    }

    internal static void EnsureLevelAllowed(SettingDefinitionInfo definition, string? appUniqueName)
    {
        if (!definition.IsOverridable)
        {
            throw new ArgumentException(
                $"Setting '{definition.UniqueName}' is not overridable, so its value can't be changed.");
        }

        var hasApp = !string.IsNullOrWhiteSpace(appUniqueName);
        if (definition.OverridableLevel == SettingOverridableLevel.AppOnly && !hasApp)
        {
            throw new ArgumentException(
                $"Setting '{definition.UniqueName}' can only be set per app. Pass --app <app unique name>.");
        }

        if (definition.OverridableLevel == SettingOverridableLevel.OrganizationOnly && hasApp)
        {
            throw new ArgumentException(
                $"Setting '{definition.UniqueName}' can only be set for the whole environment. Drop --app.");
        }
    }

    private static async Task<SettingDefinitionInfo?> GetDefinitionAsync(
        HttpClient http, Uri envUri, string token, string settingName, CancellationToken ct)
    {
        var filter = Uri.EscapeDataString($"uniquename eq '{settingName.Replace("'", "''")}'");
        var url = new Uri(envUri,
            $"{SettingDefinitionsPath}?$select=uniquename,datatype,overridablelevel,isoverridable&$filter={filter}");
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct)
            .ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Reading setting definition '{settingName}' failed ({(int)response.StatusCode}): {Truncate(body, 500)}");
        }

        return ParseDefinition(body);
    }

    internal static SettingDefinitionInfo? ParseDefinition(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("value", out var rows)
            || rows.ValueKind != JsonValueKind.Array
            || rows.GetArrayLength() == 0)
        {
            return null;
        }

        var row = rows[0];
        var name = row.GetProperty("uniquename").GetString()!;
        var dataType = row.TryGetProperty("datatype", out var dt) && dt.ValueKind == JsonValueKind.Number
            ? (SettingDataType)dt.GetInt32()
            : SettingDataType.String;
        var level = row.TryGetProperty("overridablelevel", out var lv) && lv.ValueKind == JsonValueKind.Number
            ? (SettingOverridableLevel)lv.GetInt32()
            : SettingOverridableLevel.AppAndOrganization;
        var overridable = !row.TryGetProperty("isoverridable", out var ov) || ov.ValueKind != JsonValueKind.False;

        return new SettingDefinitionInfo(name, dataType, level, overridable);
    }

    internal static string ExtractErrorMessage(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var error)
                && error.TryGetProperty("message", out var message)
                && message.ValueKind == JsonValueKind.String)
            {
                return message.GetString()!;
            }
        }
        catch (JsonException)
        {
            // Not a Dataverse error payload; fall back to the raw body below.
        }

        return Truncate(body, 500);
    }

    /// <summary>
    /// Parses the <c>SettingDetailCollection</c> from the
    /// <c>RetrieveSettingList()</c> response.
    /// </summary>
    internal static IReadOnlyList<EnvironmentSetting> ParseSettingList(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (!root.TryGetProperty("SettingDetailCollection", out var collection)
            || collection.ValueKind != JsonValueKind.Array)
            return Array.Empty<EnvironmentSetting>();

        var settings = new List<EnvironmentSetting>();
        foreach (var item in collection.EnumerateArray())
        {
            if (!item.TryGetProperty("Name", out var nameProp)
                || nameProp.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(nameProp.GetString()))
                continue;

            object? value = null;
            if (item.TryGetProperty("Value", out var valueProp))
            {
                value = valueProp.ValueKind switch
                {
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    JsonValueKind.Number => valueProp.TryGetInt32(out var i) ? i : valueProp.GetDouble(),
                    JsonValueKind.String => valueProp.GetString(),
                    JsonValueKind.Null => null,
                    _ => valueProp.GetRawText(),
                };
            }

            settings.Add(new EnvironmentSetting(nameProp.GetString()!, value));
        }

        return settings;
    }

    private static Uri GetEnvironmentUri(Connection connection)
    {
        if (string.IsNullOrWhiteSpace(connection.EnvironmentUrl)
            || !Uri.TryCreate(connection.EnvironmentUrl, UriKind.Absolute, out var uri))
            throw new InvalidOperationException(
                $"Connection '{connection.Id}' is missing a valid EnvironmentUrl.");
        return uri.AbsoluteUri.EndsWith('/') ? uri : new Uri(uri.AbsoluteUri + "/");
    }

    private static string Truncate(string s, int max)
        => string.IsNullOrEmpty(s) ? string.Empty : (s.Length <= max ? s : s[..max] + "...");
}
