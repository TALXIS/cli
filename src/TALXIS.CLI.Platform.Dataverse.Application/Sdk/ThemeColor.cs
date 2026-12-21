using System.Globalization;

namespace TALXIS.CLI.Platform.Dataverse.Application.Sdk;

/// <summary>
/// An sRGB color parsed from HEX, with the bits of color math the theme builder needs.
/// </summary>
internal readonly record struct ThemeColor(byte R, byte G, byte B)
{
    public static readonly ThemeColor White = new(255, 255, 255);
    public static readonly ThemeColor Black = new(0, 0, 0);

    public static ThemeColor Parse(string value, string optionName)
    {
        if (!TryParse(value, out var color))
        {
            throw new ArgumentException(
                $"{optionName} must be a HEX color like #212121 or #FFF. Got '{value}'.");
        }

        return color;
    }

    public static bool TryParse(string? value, out ThemeColor color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(value)) return false;

        var hex = value.Trim().TrimStart('#');
        if (hex.Length == 3) hex = string.Concat(hex.Select(c => new string(c, 2)));
        if (hex.Length != 6) return false;
        if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb)) return false;

        color = new ThemeColor((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return true;
    }

    /// <summary>
    /// WCAG 2.x relative luminance, 0 (black) to 1 (white).
    /// </summary>
    public double RelativeLuminance => 0.2126 * Linear(R) + 0.7152 * Linear(G) + 0.0722 * Linear(B);

    public ThemeColor MixWith(ThemeColor other, double amount) => new(
        Mix(R, other.R, amount),
        Mix(G, other.G, amount),
        Mix(B, other.B, amount));

    public double ContrastWith(ThemeColor other)
    {
        var a = RelativeLuminance + 0.05;
        var b = other.RelativeLuminance + 0.05;
        return a > b ? a / b : b / a;
    }

    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

    public override string ToString() => ToHex();

    private static double Linear(byte channel)
    {
        var c = channel / 255.0;
        return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    private static byte Mix(byte from, byte to, double amount)
        => (byte)Math.Round(from + (to - from) * amount, MidpointRounding.AwayFromZero);
}
