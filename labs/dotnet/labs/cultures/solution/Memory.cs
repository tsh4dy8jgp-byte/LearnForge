// lab:begin Step 8, from memory. Write Memory.Seconds(text) returning a double. Accept a positive finite invariant number with NumberStyles.Float syntax. Reject grouping, malformed input, zero, negative and non-finite values with FormatException. Leave the caller’s culture unchanged.
using System.Globalization;
public static class Memory
{
    public static double Seconds(string text)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            && double.IsFinite(value) && value > 0) return value;
        throw new FormatException("Invalid timeout.");
    }
}
// lab:end
