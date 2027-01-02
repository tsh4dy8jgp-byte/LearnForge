/// <summary>
/// Compares the names of all tests before and after a migration, and returns one line for each loss, sorted by name.
/// - A name can have arguments in brackets: Shop.PayTests.Pays("4.50",450). Each runner writes them in its own way, so only the number of cases of a method is compared.
/// - A nested class is written with + by one runner and with . by the other: Tests+Pay.Pays is Tests.Pay.Pays.
/// - A method without any case left: "NAME: lost". One with fewer cases than before: "NAME: 1 of 3 cases".
/// - New tests and more cases are fine.
/// </summary>
public static class Migration
{
    public static IReadOnlyList<string> Compare(IEnumerable<string> old, IEnumerable<string> current)
    {
        // lab:begin Challenge: fulfil the contract above.
        static Dictionary<string, int> Count(IEnumerable<string> names) => names.CountBy(n => n.Split('(')[0].Replace('+', '.')).ToDictionary();
        var before = Count(old);
        var after = Count(current);
        return before.Keys.Where(name => after.GetValueOrDefault(name) is var now && before[name] > now)
            .OrderBy(m => m, StringComparer.Ordinal)
            .Select(name => after.TryGetValue(name, out var now) ? $"{name}: {now} of {before[name]} cases" : $"{name}: lost").ToArray();
        // lab:end
    }
}
