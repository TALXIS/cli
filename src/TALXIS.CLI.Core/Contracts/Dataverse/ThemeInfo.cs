namespace TALXIS.CLI.Core.Contracts.Dataverse;

/// <summary>
/// Current theme of an environment. <see cref="ThemeWebResourceName"/> is <c>null</c> when the default theme is used.
/// </summary>
public sealed record ThemeInfo(
    string? ThemeWebResourceName,
    Guid? ThemeWebResourceId,
    string? ThemeXml);
