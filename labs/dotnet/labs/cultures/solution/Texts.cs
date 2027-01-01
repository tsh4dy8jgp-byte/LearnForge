using System.Globalization;
using System.Text;

public static class Texts
{
    /// <summary>Reads a number from a file that a German program wrote: "1.234,50" is 1234.50.</summary>
    public static decimal FromGermanFile(string text)
    {
        // lab:begin Step 1: say which culture the text has. Do not rely on the computer.
        return decimal.Parse(text, NumberStyles.Number, CultureInfo.GetCultureInfo("de-DE"));
        // lab:end
    }

    /// <summary>"price=12.5;weight=0.75", for a program to read. It is the same on every computer.</summary>
    public static string ForMachine(decimal price, double weight)
    {
        // lab:begin Step 2: an interpolated string uses the culture of the computer.
        // lab:give return $"price={price};weight={weight}";
        return string.Create(CultureInfo.InvariantCulture, $"price={price};weight={weight}");
        // lab:end
    }

    /// <summary>Writes a moment so that Read gives back exactly the same moment, in any culture and time zone.</summary>
    public static string Write(DateTimeOffset moment)
    {
        // lab:begin Step 3: there is a standard format for this, with one letter.
        return moment.ToString("O", CultureInfo.InvariantCulture);
        // lab:end
    }

    /// <summary>Reads what Write has written. Any other form is a FormatException.</summary>
    public static DateTimeOffset Read(string text)
    {
        // lab:begin Step 3, second part: be strict about the form.
        return DateTimeOffset.ParseExact(text, "O", CultureInfo.InvariantCulture);
        // lab:end
    }

    /// <summary>Whether a name ends with .log or .ini, in any case. Also on a Turkish computer, where the small form of "I" is not "i".</summary>
    public static bool IsLogOrIni(string file)
    {
        // lab:begin Step 4: names of files, keys and codes are not language.
        // lab:give return file.ToLower().EndsWith(".log") || file.ToLower().EndsWith(".ini");
        return file.EndsWith(".log", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".ini", StringComparison.OrdinalIgnoreCase);
        // lab:end
    }

    /// <summary>Runs a test in a culture, and restores the cultures before it, also after a failure.</summary>
    public static async Task InCulture(string name, Func<Task> test)
    {
        // lab:begin Step 5: there are two cultures: one for formats, one for translated texts.
        var (format, texts) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
            await test();
        }
        finally { (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (format, texts); }
        // lab:end
    }

    /// <summary>Whether two texts look the same on a page. Every kind of space counts as a normal one, and é may be one character or two.</summary>
    public static bool LookSame(string expected, string actual)
    {
        // lab:begin Step 6: French prices contain spaces that are not the one on your keyboard.
        return Plain(expected) == Plain(actual);

        static string Plain(string text) => string.Concat(text.Normalize(NormalizationForm.FormC).Select(c => char.IsWhiteSpace(c) ? ' ' : c));
        // lab:end
    }
}
