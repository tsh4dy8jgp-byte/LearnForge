using System.Net.Http.Json;
using System.Text.Json;

public sealed class GraphException(string message) : Exception(message);

public static class Graph
{
    /// <summary>The body for a question about the name and the price of one product.</summary>
    public static string Body(string name)
    {
        // lab:begin Step 1: what happens to a name with a quote in it?
        // lab:give return "{ \"query\": \"query { product(name: '" + name + "') { name cents } }\" }";
        return JsonSerializer.Serialize(new
        {
            query = "query Product($name: String!) { product(name: $name) { name cents } }",
            variables = new { name }
        });
        // lab:end
    }

    // lab:begin Steps 2 and 3: a helper that reads the errors would be useful for both.
    // lab:give
    private static string[] Errors(JsonElement answer) => !answer.TryGetProperty("errors", out var errors) ? [] :
        errors.EnumerateArray().Select(e => e.GetProperty("message").GetString() + (e.TryGetProperty("path", out var path) ? $" ({string.Join(".", path.EnumerateArray())})" : "")).ToArray();
    // lab:end

    public static JsonElement Data(JsonElement answer)
    {
        // lab:begin Step 2: errors first.
        // lab:give throw new NotImplementedException();
        if (Errors(answer) is { Length: > 0 } errors) throw new GraphException(string.Join("; ", errors));
        return answer.GetProperty("data");
        // lab:end
    }

    public static (JsonElement Data, string[] Errors) Partial(JsonElement answer)
    {
        // lab:begin Step 3: data and errors side by side.
        var errors = Errors(answer);
        if (answer.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object) return (data, errors);
        throw new GraphException(errors.Length > 0 ? string.Join("; ", errors) : "no data");
        // lab:end
    }

    public static async Task<(int First, int Second)> ComparePrices(HttpClient http, string first, string second)
    {
        // lab:begin Step 4: one request with two aliases.
        // lab:give await Task.CompletedTask;
        // lab:give throw new NotImplementedException();
        var data = await Ask(http, "query Compare($a: String!, $b: String!) { first: product(name: $a) { cents } second: product(name: $b) { cents } }", new { a = first, b = second });
        return (data.GetProperty("first").GetProperty("cents").GetInt32(), data.GetProperty("second").GetProperty("cents").GetInt32());
        // lab:end
    }

    public static async Task<IReadOnlyList<int>> AllOrders(HttpClient http)
    {
        // lab:begin Step 5: page by page.
        // lab:give await Task.CompletedTask;
        // lab:give throw new NotImplementedException();
        var found = new List<int>();
        for (string? after = null; ;)
        {
            var orders = (await Ask(http, "query Orders($after: String) { orders(after: $after) { nodes { id } pageInfo { hasNextPage endCursor } } }", new { after })).GetProperty("orders");
            found.AddRange(orders.GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("id").GetInt32()));
            var page = orders.GetProperty("pageInfo");
            if (!page.GetProperty("hasNextPage").GetBoolean()) return found;
            var next = page.GetProperty("endCursor").GetString();
            if (next == after) throw new InvalidOperationException($"The cursor {next} does not move.");
            after = next;
        }
        // lab:end
    }

    private static async Task<JsonElement> Ask(HttpClient http, string query, object variables)
    {
        using var response = await http.PostAsJsonAsync("/graphql", new { query, variables });
        response.EnsureSuccessStatusCode();
        return Data(await response.Content.ReadFromJsonAsync<JsonElement>());
    }
}
