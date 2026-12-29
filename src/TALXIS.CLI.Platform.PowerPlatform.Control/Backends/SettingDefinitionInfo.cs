namespace TALXIS.CLI.Platform.PowerPlatform.Control;

/// <summary>
/// The parts of a Dataverse <c>settingdefinition</c> row needed to write a value.
/// </summary>
internal sealed record SettingDefinitionInfo(
    string UniqueName,
    SettingDataType DataType,
    SettingOverridableLevel OverridableLevel,
    bool IsOverridable);
