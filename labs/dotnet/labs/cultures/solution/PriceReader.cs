using System.Globalization;

public sealed record Price(decimal Amount, string Currency);

/// <summary>
/// Reads a price from a page, for a test that checks a shop in several countries.
///
/// Read(text, culture) returns the amount and the currency code:
///   ("1.234,50 €", "de-DE") -> 1234.50 EUR      ("€1,234.50", "en-IE") -> 1234.50 EUR
///   ("$1,234.50", "en-US")  -> 1234.50 USD      ("1 234,50 €", "fr-FR") -> 1234.50 EUR, with any kind of space
///   ("£0.99", "en-GB")      -> 0.99 GBP         ("-5,00 €", "de-DE")    -> -5.00 EUR
/// - The symbols €, $ and £ stand for EUR, USD and GBP, before or after the amount. Without a symbol, or with two, it is a FormatException.
/// - Groups of thousands are optional. When there are any, each one after the first has exactly three digits. Decimals are optional.
/// - Everything else is a FormatException that contains the text. Above all: an English "1.50 €" in a German shop must not become 150.
/// - The culture of the computer makes no difference.
/// </summary>
public static class PriceReader
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public static Price Read(string text, string culture) => throw new NotImplementedException();
    private static readonly Dictionary<char, string> Codes = new() { ['€'] = "EUR", ['$'] = "USD", ['£'] = "GBP" };

    public static Price Read(string text, string culture)
    {
        var symbols = text.Where(Codes.ContainsKey).ToArray();
        if (symbols.Length != 1) throw Wrong();
        var trimmed = text.Trim();
        if (trimmed[0] != symbols[0] && trimmed[^1] != symbols[0] && !trimmed.StartsWith("-" + symbols[0])) throw Wrong();

        var format = CultureInfo.GetCultureInfo(culture).NumberFormat;
        var group = Space(format.NumberGroupSeparator);
        var number = Space(trimmed.Replace(symbols[0].ToString(), "")).Trim();
        var negative = number.StartsWith('-');
        if (negative) number = number[1..];

        var parts = number.Split(format.NumberDecimalSeparator);
        var groups = parts[0].Split(group);
        // The parser of .NET skips group separators wherever they stand, so the groups are checked here.
        if (parts.Length > 2 || !parts.Concat(groups).All(p => p.Length > 0) || !groups.Concat(parts[1..]).All(p => p.All(char.IsAsciiDigit))) throw Wrong();
        if (groups.Length > 1 && (groups[0].Length > 3 || groups[1..].Any(g => g.Length != 3))) throw Wrong();

        var amount = decimal.Parse(string.Concat(groups) + (parts.Length == 2 ? "." + parts[1] : ""), CultureInfo.InvariantCulture);
        return new(negative ? -amount : amount, Codes[symbols[0]]);

        FormatException Wrong() => new($"\"{text}\" is not a price in {culture}.");
    }

    private static string Space(string text) => string.Concat(text.Select(c => char.IsWhiteSpace(c) ? ' ' : c));
    // lab:end
}
