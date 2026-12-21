using System.Text;
using System.Xml.Linq;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using TALXIS.CLI.Core.Contracts.Dataverse;

namespace TALXIS.CLI.Platform.Dataverse.Application.Sdk;

/// <summary>
/// Creates, reads and resets the modern app theme of an environment.
/// </summary>
internal static class ThemeManager
{
    public const string SettingName = "CustomThemeDefinition";
    private const int WebResourceComponentType = 61;

    public static async Task<ThemeSetResult> SetAsync(
        IOrganizationServiceAsync2 service, ThemeSetOptions options, CancellationToken ct)
    {
        var baseColor = ThemeColor.Parse(options.BaseColor, "--base-color");
        var header = BuildHeader(options, baseColor);

        if (options.LogoPath is not null && !File.Exists(options.LogoPath))
        {
            throw new ArgumentException($"Logo file '{options.LogoPath}' was not found.");
        }

        var themeName = options.Name
            ?? await DefaultThemeNameAsync(service, options.SolutionUniqueName, ct).ConfigureAwait(false);

        string? logoName = null;
        Guid? logoId = null;
        if (options.LogoPath is not null)
        {
            var logoType = WebResourceImageType.FromPath(options.LogoPath);
            logoName = $"{themeName}_logo{Path.GetExtension(options.LogoPath).ToLowerInvariant()}";
            var bytes = await File.ReadAllBytesAsync(options.LogoPath, ct).ConfigureAwait(false);
            logoId = await UpsertWebResourceAsync(service, logoName, "Theme logo", logoType, bytes, ct)
                .ConfigureAwait(false);
        }

        var xml = ThemeXmlBuilder.Build(baseColor, header, logoName, options.LogoTooltip, options.Font);
        var themeId = await UpsertWebResourceAsync(
                service, themeName, "Custom theme", WebResourceImageType.Xml, Encoding.UTF8.GetBytes(xml), ct)
            .ConfigureAwait(false);

        var ids = logoId is { } l ? new[] { l, themeId } : new[] { themeId };

        if (!string.IsNullOrWhiteSpace(options.SolutionUniqueName))
        {
            foreach (var id in ids)
            {
                await service.ExecuteAsync(new AddSolutionComponentRequest
                {
                    ComponentId = id,
                    ComponentType = WebResourceComponentType,
                    SolutionUniqueName = options.SolutionUniqueName,
                }, ct).ConfigureAwait(false);
            }
        }

        await PublishWebResourcesAsync(service, ids, ct).ConfigureAwait(false);

        var save = new OrganizationRequest("SaveSettingValue")
        {
            ["SettingName"] = SettingName,
            ["Value"] = themeName,
        };
        if (!string.IsNullOrWhiteSpace(options.SolutionUniqueName)) save["SolutionUniqueName"] = options.SolutionUniqueName;
        await service.ExecuteAsync(save, ct).ConfigureAwait(false);

        return new ThemeSetResult(themeName, themeId, logoName, logoId, xml, options.SolutionUniqueName);
    }

    public static async Task<ThemeInfo> GetAsync(IOrganizationServiceAsync2 service, CancellationToken ct)
    {
        var rows = await GetOrganizationSettingsAsync(service, ct).ConfigureAwait(false);
        var name = rows.Select(r => NormalizeSettingValue(r.GetAttributeValue<string>("value")))
            .FirstOrDefault(v => !string.IsNullOrEmpty(v));
        if (name is null) return new ThemeInfo(null, null, null);

        var webResource = await FindWebResourceAsync(service, name, includeContent: true, ct).ConfigureAwait(false);
        if (webResource is null) return new ThemeInfo(name, null, null);

        var content = webResource.GetAttributeValue<string>("content");
        string? xml = null;
        if (!string.IsNullOrEmpty(content))
        {
            xml = Encoding.UTF8.GetString(Convert.FromBase64String(content)).TrimStart('\uFEFF');
        }

        return new ThemeInfo(name, webResource.Id, xml);
    }

    public static async Task<string?> ResetAsync(IOrganizationServiceAsync2 service, CancellationToken ct)
    {
        var rows = await GetOrganizationSettingsAsync(service, ct).ConfigureAwait(false);
        if (rows.Count == 0) return null;

        var previous = rows.Select(r => NormalizeSettingValue(r.GetAttributeValue<string>("value")))
            .FirstOrDefault(v => !string.IsNullOrEmpty(v));

        foreach (var row in rows)
        {
            await service.DeleteAsync("organizationsetting", row.Id, ct).ConfigureAwait(false);
        }

        return previous;
    }

    internal static AppHeaderColorSet? BuildHeader(ThemeSetOptions options, ThemeColor baseColor)
    {
        var anyHeaderOption = options.HeaderBackground is not null
            || options.HeaderForeground is not null
            || options.HeaderBackgroundHover is not null
            || options.HeaderBackgroundPressed is not null
            || options.HeaderBackgroundSelected is not null;
        if (!anyHeaderOption) return null;

        var background = options.HeaderBackground is null
            ? baseColor
            : ThemeColor.Parse(options.HeaderBackground, "--header-background");

        return AppHeaderColorDeriver.Derive(
            background,
            ParseOptional(options.HeaderForeground, "--header-foreground"),
            ParseOptional(options.HeaderBackgroundHover, "--header-background-hover"),
            ParseOptional(options.HeaderBackgroundPressed, "--header-background-pressed"),
            ParseOptional(options.HeaderBackgroundSelected, "--header-background-selected"));
    }

    /// <summary>
    /// Setting values of type String can come back JSON-quoted (the definition default is <c>""</c>).
    /// </summary>
    internal static string? NormalizeSettingValue(string? value)
    {
        if (value is null) return null;
        var trimmed = value.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"') trimmed = trimmed[1..^1];
        return trimmed.Length == 0 ? null : trimmed;
    }

    private static ThemeColor? ParseOptional(string? value, string optionName)
        => value is null ? null : ThemeColor.Parse(value, optionName);

    private static async Task<string> DefaultThemeNameAsync(
        IOrganizationServiceAsync2 service, string? solutionUniqueName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(solutionUniqueName))
        {
            throw new ArgumentException(
                "Pass --name <prefix>_theme, or --solution <unique name> to name the theme after the solution's publisher prefix.");
        }

        var query = new QueryExpression("solution") { ColumnSet = new ColumnSet("uniquename"), TopCount = 1 };
        query.Criteria.AddCondition("uniquename", ConditionOperator.Equal, solutionUniqueName);
        var publisher = query.AddLink("publisher", "publisherid", "publisherid");
        publisher.EntityAlias = "pub";
        publisher.Columns = new ColumnSet("customizationprefix");

        var result = await service.RetrieveMultipleAsync(query, ct).ConfigureAwait(false);
        if (result.Entities.Count == 0)
        {
            throw new ArgumentException($"Solution '{solutionUniqueName}' was not found.");
        }

        var prefix = result.Entities[0].GetAttributeValue<AliasedValue>("pub.customizationprefix")?.Value as string;
        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new InvalidOperationException($"Could not read the publisher prefix of solution '{solutionUniqueName}'.");
        }

        return $"{prefix}_customtheme";
    }

    private static async Task<Guid> UpsertWebResourceAsync(
        IOrganizationServiceAsync2 service, string name, string displayName, int type, byte[] content, CancellationToken ct)
    {
        var base64 = Convert.ToBase64String(content);
        var existing = await FindWebResourceAsync(service, name, includeContent: false, ct).ConfigureAwait(false);

        if (existing is null)
        {
            return await service.CreateAsync(new Entity("webresource")
            {
                ["name"] = name,
                ["displayname"] = displayName,
                ["webresourcetype"] = new OptionSetValue(type),
                ["content"] = base64,
            }, ct).ConfigureAwait(false);
        }

        var existingType = existing.GetAttributeValue<OptionSetValue>("webresourcetype")?.Value;
        if (existingType is not null && existingType != type)
        {
            throw new ArgumentException(
                $"Web resource '{name}' already exists with a different type ({existingType}). Pick another --name.");
        }

        await service.UpdateAsync(new Entity("webresource", existing.Id) { ["content"] = base64 }, ct)
            .ConfigureAwait(false);
        return existing.Id;
    }

    private static async Task<Entity?> FindWebResourceAsync(
        IOrganizationServiceAsync2 service, string name, bool includeContent, CancellationToken ct)
    {
        var columns = includeContent
            ? new ColumnSet("name", "webresourcetype", "content")
            : new ColumnSet("name", "webresourcetype");
        var query = new QueryExpression("webresource") { ColumnSet = columns, TopCount = 1 };
        query.Criteria.AddCondition("name", ConditionOperator.Equal, name);

        var result = await service.RetrieveMultipleAsync(query, ct).ConfigureAwait(false);
        return result.Entities.Count > 0 ? result.Entities[0] : null;
    }

    private static async Task<IReadOnlyList<Entity>> GetOrganizationSettingsAsync(
        IOrganizationServiceAsync2 service, CancellationToken ct)
    {
        var query = new QueryExpression("organizationsetting") { ColumnSet = new ColumnSet("value", "uniquename") };
        var definition = query.AddLink("settingdefinition", "settingdefinitionid", "settingdefinitionid");
        definition.LinkCriteria.AddCondition("uniquename", ConditionOperator.Equal, SettingName);

        var result = await service.RetrieveMultipleAsync(query, ct).ConfigureAwait(false);
        return result.Entities.ToList();
    }

    private static async Task PublishWebResourcesAsync(
        IOrganizationServiceAsync2 service, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var xml = new XElement("importexportxml",
            new XElement("webresources", ids.Select(id => new XElement("webresource", id.ToString("B")))));
        await service.ExecuteAsync(new PublishXmlRequest { ParameterXml = xml.ToString(SaveOptions.DisableFormatting) }, ct)
            .ConfigureAwait(false);
    }
}
