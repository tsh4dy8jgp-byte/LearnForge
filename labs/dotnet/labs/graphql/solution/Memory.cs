// lab:begin Write Memory.EnsureNoErrors(json) returning the data JsonElement when errors is absent or empty, or throwing GraphException with joined "message (path)" entries when errors has items.
using System.Text.Json;

public static class Memory
{
    public static JsonElement EnsureNoErrors(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
        {
            var messages = errors.EnumerateArray().Select(e =>
            {
                var msg = e.GetProperty("message").GetString() ?? "error";
                return e.TryGetProperty("path", out var path) && path.ValueKind == JsonValueKind.Array
                    ? $"{msg} ({string.Join(".", path.EnumerateArray())})"
                    : msg;
            });
            throw new GraphException(string.Join("; ", messages));
        }
        return root.GetProperty("data").Clone();
    }
}
// lab:end
