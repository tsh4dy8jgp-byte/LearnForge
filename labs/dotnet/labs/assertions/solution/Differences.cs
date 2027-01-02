public record Country(string Code);
public record Address(string City, string Zip, Country? Country = null);
public record Customer(string Name, int Age, Address? Address, string? Phone);

public static class Differences
{
    /// <summary>One line for each property that differs. Nested objects are compared property by property.</summary>
    public static IReadOnlyList<string> Between(object expected, object actual)
    {
        // lab:begin Step 4: walk through the properties.
        var found = new List<string>();
        Walk(expected.GetType(), expected, actual, "", found);
        return found;
        // lab:end
    }

    // lab:begin Step 4: a second method may help you to go deeper.
    // lab:give
    private static void Walk(Type type, object holdsExpected, object holdsActual, string path, List<string> found)
    {
        foreach (var property in type.GetProperties())
        {
            var (expected, actual) = (property.GetValue(holdsExpected), property.GetValue(holdsActual));
            if (Equals(expected, actual)) continue;
            if (expected is null || actual is null || property.PropertyType.Namespace?.StartsWith("System") == true)
                found.Add($"{path}{property.Name}: expected {expected ?? "null"}, was {actual ?? "null"}");
            else Walk(property.PropertyType, expected, actual, path + property.Name + ".", found);
        }
    }
    // lab:end
}
