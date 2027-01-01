using System.Globalization;
using NUnit.Framework;

/// <summary>
/// Reads test cases from a text table. The first line names the columns: name | text | cents | until
/// - Each further line is one case with the arguments (string text, int cents), and the name from its first cell. Empty lines are skipped.
/// - until is empty, or a day such as 2027-03-01. Until this day the case is ignored with the reason "known bug". From this day on it runs again.
/// - A line without exactly four cells, or with cents that are no number, is a FormatException. Its message begins with "Line N", counted from 1 in the whole text.
/// - A repeated name is a FormatException that names it in quotes. It comes when Read is called, and not when somebody reads the first case.
/// </summary>
public static class CaseTable
{
    public static IEnumerable<TestCaseData> Read(string table)
    {
        // lab:begin Challenge: fulfil the contract above.
        var cases = new List<TestCaseData>();
        var number = 0;
        foreach (var line in table.Split('\n'))
        {
            number++;
            if (number == 1 || string.IsNullOrWhiteSpace(line)) continue;
            var cells = line.Split('|', StringSplitOptions.TrimEntries);
            if (cells.Length != 4 || !int.TryParse(cells[2], CultureInfo.InvariantCulture, out var cents)) throw new FormatException($"Line {number} needs: name | text | cents | until");
            if (cases.Any(c => c.TestName == cells[0])) throw new FormatException($"Line {number} repeats the name \"{cells[0]}\".");
            var test = new TestCaseData(cells[1], cents).SetName(cells[0]);
            if (cells[3].Length > 0 && DateTimeOffset.ParseExact(cells[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal) is var day && day > DateTimeOffset.UtcNow)
                test.Ignore("known bug").Until(day);
            cases.Add(test);
        }
        return cases;
        // lab:end
    }
}
