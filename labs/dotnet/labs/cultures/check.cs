using System.Globalization;
using Labs.Checks;

public static class On
{
    /// <summary>Runs a part of a check as if this computer had another culture.</summary>
    public static void Computer(string culture, Action action)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        if (CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator == "." && culture == "de-DE") Check.Skip("This .NET has no data for cultures (InvariantGlobalization). On Linux, install the ICU libraries, such as libicu.");
        try { action(); } finally { CultureInfo.CurrentCulture = before; }
    }
}

public static class Step1
{
    public static void Run()
    {
        foreach (var computer in new[] { "de-DE", "en-US" })
            On.Computer(computer, () =>
            {
                foreach (var (text, value) in new[] { ("12,5", 12.5m), ("1.234,50", 1234.50m) })
                    try { Check.Equal(value, Texts.FromGermanFile(text), $"{text} on a computer with {computer}", "FromGermanFile"); }
                    catch (FormatException error) { Check.Fail($"{text} on a computer with {computer}: {Check.Show(value)}", error.Message, "FromGermanFile"); }
            });
    }
}

public static class Step2
{
    public static void Run()
    {
        foreach (var computer in new[] { "en-US", "de-DE" })
            On.Computer(computer, () => Check.Equal("price=12.5;weight=0.75", Texts.ForMachine(12.5m, 0.75), $"the text on a computer with {computer}", "ForMachine: InvariantCulture"));
    }
}

public static class Step3
{
    public static void Run()
    {
        var moment = new DateTimeOffset(2027, 2, 1, 9, 30, 15, TimeSpan.FromHours(5)).AddTicks(1234567);
        foreach (var computer in new[] { "de-DE", "th-TH", "ar-SA" })
            On.Computer(computer, () =>
            {
                var text = Texts.Write(moment);
                Check.That(text.Contains("2027"), $"a text with the year 2027 on a computer with {computer}", text, "Write: some cultures count other years");
                var back = Texts.Read(text);
                Check.Equal(moment, back, $"the moment after writing and reading with {computer}", "Write: format O keeps every digit");
                Check.Equal(moment.Offset, back.Offset, "the offset", "Write");
            });
        Check.Throws<FormatException>(() => Texts.Read("01/02/2027"), "01/02/2027, which is January or February", "Read: ParseExact");
    }
}

public static class Step4
{
    public static void Run()
    {
        foreach (var computer in new[] { "en-US", "tr-TR" })
            On.Computer(computer, () =>
            {
                Check.Equal(true, Texts.IsLogOrIni("SETTINGS.INI"), $"SETTINGS.INI on a computer with {computer}", "IsLogOrIni: StringComparison.OrdinalIgnoreCase");
                Check.Equal(true, Texts.IsLogOrIni("run.Log"), $"run.Log on a computer with {computer}", "IsLogOrIni");
                Check.Equal(false, Texts.IsLogOrIni("login"), $"login on a computer with {computer}", "IsLogOrIni");
            });
    }
}

public static class Step5
{
    public static async Task Run()
    {
        var before = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (new("en-GB"), new("en-US"));
        var inside = "";
        await Texts.InCulture("de-DE", async () => { await Task.Delay(10); inside = $"{1.5} {CultureInfo.CurrentUICulture.Name}"; });
        Check.Equal("1,5 de-DE", inside, "a number and the language of texts inside the test, after an await", "InCulture: set both cultures, and await the test");
        Check.Equal(("en-GB", "en-US"), (CultureInfo.CurrentCulture.Name, CultureInfo.CurrentUICulture.Name), "both cultures afterwards", "InCulture: keep the two apart");
        // Without an await in front, an async method restores the cultures of its caller itself. A synchronous failure shows more.
        await Check.ThrowsAsync<TimeoutException>(() => Texts.InCulture("de-DE", () => throw new TimeoutException()), "a test that fails", "InCulture");
        Check.Equal("en-GB", CultureInfo.CurrentCulture.Name, "the culture after a failure", "InCulture: finally");
    }
}

public static class Step6
{
    public static void Run()
    {
        Check.Equal(true, Texts.LookSame("1 234,50 €", "1\u202F234,50\u00A0€"), "a French price, typed and from the page", "LookSame: char.IsWhiteSpace knows all spaces");
        Check.Equal(true, Texts.LookSame("Café", "Cafe\u0301"), "Café with é as one and as two characters", "LookSame: Normalize");
        Check.Equal(false, Texts.LookSame("1 234", "1234"), "a text with and one without a space", "LookSame: do not remove spaces");
        Check.Equal(false, Texts.LookSame("Cafe", "Café"), "Cafe and Café", "LookSame");
    }
}

public static class Step7
{
    public static void Run()
    {
        (string Text, string Culture, decimal Amount, string Currency)[] good =
        [
            ("1.234,50 €", "de-DE", 1234.50m, "EUR"), ("€1,234.50", "en-IE", 1234.50m, "EUR"), ("$1,234.50", "en-US", 1234.50m, "USD"),
            ("1\u202F234,50\u00A0€", "fr-FR", 1234.50m, "EUR"), ("1 234,50 €", "fr-FR", 1234.50m, "EUR"), ("1\u00A0234,50 €", "fr-FR", 1234.50m, "EUR"),
            ("£0.99", "en-GB", 0.99m, "GBP"), ("-5,00 €", "de-DE", -5m, "EUR"), ("1234,5 €", "de-DE", 1234.5m, "EUR"), ("12 €", "de-DE", 12m, "EUR"), ("-$5.00", "en-US", -5m, "USD"), ("1.234.567 €", "de-DE", 1234567m, "EUR"),
        ];
        foreach (var computer in new[] { "en-US", "de-DE" })
            On.Computer(computer, () =>
            {
                foreach (var (text, culture, amount, currency) in good)
                {
                    Price price;
                    try { price = PriceReader.Read(text, culture); }
                    catch (FormatException) { Check.Fail($"\"{text}\" in {culture} is a price", "a FormatException", "Read"); return; }
                    Check.Equal(new Price(amount, currency), price, $"\"{text}\" in {culture} on a computer with {computer}", "Read");
                }
            });
        foreach (var (text, culture, why) in new[] {
            ("1.50 €", "de-DE", "groups have three digits"), ("1,234.50 €", "de-DE", "the separators are in the wrong order"), ("$1.234,50", "en-US", "the separators are in the wrong order"),
            ("12.34.567 €", "de-DE", "groups have three digits"), ("1234.567 €", "de-DE", "the first group is too long"), ("12,50", "de-DE", "there is no currency"), ("€12 $", "en-US", "there are two currencies"),
            ("about 12 €", "de-DE", "there is a word"), ("€", "en-IE", "there is no number"), ("1,2,3 €", "de-DE", "there are two decimal commas"), ("12€50", "en-IE", "the symbol is in the middle"), ("5,00- €", "de-DE", "the sign is at the end") })
        {
            try { Check.Fail($"a FormatException for \"{text}\" in {culture}, because {why}", PriceReader.Read(text, culture).ToString(), "Read: decimal.Parse is not strict about groups"); }
            catch (FormatException error) { Check.That(error.Message.Contains(text), $"a message that contains \"{text}\"", error.Message, "Read"); }
        }
    }
}

public static class Step8
{
    public static void Run()
    {
        foreach (var culture in new[] { "de-DE", "en-US" })
            On.Computer(culture, () =>
            {
                Check.Equal(1.5, Memory.Seconds("1.5"), "a fractional timeout", "Seconds: use the wire culture");
                Check.Equal(20.0, Memory.Seconds("2e1"), "scientific notation", "Seconds");
                foreach (var bad in new[] { "1,500", "0", "-1", "1e999", "NaN", "late" })
                    Check.Throws<FormatException>(() => Memory.Seconds(bad), $"invalid timeout {bad}", "Seconds: reject grouping and non-finite values");
                Check.Equal(culture, CultureInfo.CurrentCulture.Name, "the caller’s culture", "Seconds");
            });
    }
}
