using System.Globalization;

namespace TALXIS.CLI.Platform.PowerPlatform.Control;

/// <summary>
/// Turns user input into the string form <c>SaveSettingValue</c> accepts for a setting's data type.
/// </summary>
internal static class SettingValueNormalizer
{
    public static string Normalize(string settingName, SettingDataType dataType, string value)
    {
        var trimmed = value.Trim();
        switch (dataType)
        {
            case SettingDataType.Boolean:
                if (TryParseBoolean(trimmed, out var b)) return b ? "true" : "false";
                throw new ArgumentException(
                    $"Setting '{settingName}' is a Boolean setting. Use true/false (also accepted: 1/0, yes/no). Got '{value}'.");

            case SettingDataType.Number:
                if (long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
                {
                    return n.ToString(CultureInfo.InvariantCulture);
                }
                if (TryParseBoolean(trimmed, out var nb)) return nb ? "1" : "0";
                throw new ArgumentException(
                    $"Setting '{settingName}' is a Number setting. Use an integer. Got '{value}'.");

            default:
                return value;
        }
    }

    private static bool TryParseBoolean(string value, out bool result)
    {
        switch (value.ToLowerInvariant())
        {
            case "true" or "1" or "yes" or "on":
                result = true;
                return true;
            case "false" or "0" or "no" or "off":
                result = false;
                return true;
            default:
                result = false;
                return false;
        }
    }
}
