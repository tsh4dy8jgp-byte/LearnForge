using System.Text.RegularExpressions;

namespace LearnForge.Core;

// WCAG contrast ratio for six-digit hex colours. Site settings and pack designs share this rule.
public static partial class ColorContrast
{
    public static bool IsHex(string? color) => color is not null && HexColor().IsMatch(color);

    public static double Ratio(string first, string second)
    {
        static double Luminance(string hex)
        {
            double Channel(int offset)
            {
                var value = Convert.ToInt32(hex.Substring(offset, 2), 16) / 255d;
                return value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
            }
            return .2126 * Channel(1) + .7152 * Channel(3) + .0722 * Channel(5);
        }
        var a = Luminance(first); var b = Luminance(second);
        return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
    }

    [GeneratedRegex(@"\A#[0-9a-fA-F]{6}\z")]
    private static partial Regex HexColor();
}
