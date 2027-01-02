using System.Text.Json;

/// <summary>
/// Compares an answer with the part of it that a test cares about. Differences returns one line for each difference, in the order of the expected JSON.
/// - Paths begin with $, such as $.order.lines[1].sku
/// - A field that only the answer has is fine. One that only the expectation has gives "PATH: missing".
/// - Arrays must have the same number of elements: "PATH: expected 1 elements, was 2". Then the elements are not compared.
/// - Numbers are equal when their values are: 4.50 is 4.5. A number and a text are never equal.
/// - The expected text "&lt;any&gt;" accepts every value except null: "PATH: expected any value, was null".
/// - Everything else: "PATH: expected X, was Y", with both values as they stand in the JSON, texts in quotes.
/// </summary>
public static class JsonMatch
{
    public static IReadOnlyList<string> Differences(string expected, string actual)
    {
        // lab:begin Challenge: fulfil the contract above.
        using var left = JsonDocument.Parse(expected);
        using var right = JsonDocument.Parse(actual);
        var differences = new List<string>();
        Walk(left.RootElement, right.RootElement, "$", differences);
        return differences;
        // lab:end
    }

    // lab:begin Challenge: helpers, if you want some.
    // lab:give
    private static void Walk(JsonElement expected, JsonElement actual, string path, List<string> differences)
    {
        if (expected.ValueKind == JsonValueKind.String && expected.GetString() == "<any>")
        {
            if (actual.ValueKind == JsonValueKind.Null) differences.Add($"{path}: expected any value, was null");
        }
        else if (expected.ValueKind != actual.ValueKind) Differ();
        else if (expected.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in expected.EnumerateObject())
            {
                var at = $"{path}.{property.Name}";
                if (!actual.TryGetProperty(property.Name, out var value)) differences.Add($"{at}: missing");
                else Walk(property.Value, value, at, differences);
            }
        }
        else if (expected.ValueKind == JsonValueKind.Array)
        {
            if (expected.GetArrayLength() != actual.GetArrayLength()) differences.Add($"{path}: expected {expected.GetArrayLength()} elements, was {actual.GetArrayLength()}");
            else foreach (var (index, element) in expected.EnumerateArray().Index()) Walk(element, actual[index], $"{path}[{index}]", differences);
        }
        else if (!(expected.ValueKind == JsonValueKind.Number ? expected.GetDecimal() == actual.GetDecimal() : expected.GetRawText() == actual.GetRawText())) Differ();

        void Differ() => differences.Add($"{path}: expected {expected.GetRawText()}, was {actual.GetRawText()}");
    }
    // lab:end
}
