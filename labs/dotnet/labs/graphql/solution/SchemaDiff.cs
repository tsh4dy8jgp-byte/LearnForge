public record Argument(string Name, string Type, bool HasDefault = false);
public record Field(string Name, string Type, Argument[] Arguments);
public record Schema(Dictionary<string, Field[]> Types);

/// <summary>
/// Says which changes of a schema can break an existing query. One line for each break, type by type and field by field, in the order of the old schema.
/// - A type, a field or an argument is gone: "Tax: removed", "Query.tax: removed", "Query.product(name): removed"
/// - A result has another type: "Query.product: Int is now String". Product to Product! is safe. Product! to Product is a break, because clients do not expect null.
/// - An argument has another type: "Query.product(name): String is now String!". Here String! to String is the safe direction.
/// - A new argument is a break only when it is required, so with ! and without a default: "Query.product(shop): new and required". It comes after the old arguments.
/// - New types and new fields are safe.
/// </summary>
public static class SchemaDiff
{
    public static IReadOnlyList<string> Breaking(Schema before, Schema after)
    {
        // lab:begin Challenge: fulfil the contract above.
        var found = new List<string>();
        foreach (var (type, fields) in before.Types)
        {
            if (!after.Types.TryGetValue(type, out var nowFields)) { found.Add($"{type}: removed"); continue; }
            foreach (var field in fields)
            {
                var at = $"{type}.{field.Name}";
                if (nowFields.FirstOrDefault(f => f.Name == field.Name) is not { } current) { found.Add($"{at}: removed"); continue; }
                var (was, now) = (field.Type, current.Type);
                var safer = now == was + "!";
                if (was != now && !safer) found.Add($"{at}: {was} is now {now}");
                foreach (var argument in field.Arguments)
                    if (current.Arguments.FirstOrDefault(a => a.Name == argument.Name) is not { } same) found.Add($"{at}({argument.Name}): removed");
                    else if (!Accepts(argument.Type, same.Type)) found.Add($"{at}({argument.Name}): {argument.Type} is now {same.Type}");
                foreach (var argument in current.Arguments.Where(a => field.Arguments.All(o => o.Name != a.Name)))
                    if (argument.Type.EndsWith('!') && !argument.HasDefault) found.Add($"{at}({argument.Name}): new and required");
            }
        }
        return found;

        static bool Accepts(string was, string now) => was == now || was == now + "!";
        // lab:end
    }
}
