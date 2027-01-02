using System.Collections.Frozen;
using System.Collections.Immutable;

/// <summary>A suite keeps the tags it was created with.</summary>
public sealed class Suite
{
    public Suite(string name, IEnumerable<string> tags)
    {
        Name = name;
        // lab:begin Step 3: the caller may go on using and changing its list.
        // lab:give Tags = (IReadOnlyList<string>)tags;
        Tags = [.. tags];
        // lab:end
    }

    public string Name { get; }
    public IReadOnlyList<string> Tags { get; }
}

/// <summary>The headers of a request. With returns a changed copy.</summary>
public sealed class Headers
{
    private readonly ImmutableDictionary<string, string> values;

    private Headers(ImmutableDictionary<string, string> values) => this.values = values;

    /// <summary>No headers. Names are compared without looking at upper and lower case.</summary>
    public static Headers Empty { get; } = new(ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

    public int Count => values.Count;
    public string? this[string name] => values.GetValueOrDefault(name);

    public Headers With(string name, string value)
    {
        // lab:begin Step 4: every change of an immutable collection returns a new collection.
        return new Headers(values.SetItem(name, value));
        // lab:end
    }
}

public static class TestData
{
    /// <summary>Roles that every test may read, and none can change.</summary>
    // lab:begin Step 5: readonly protects the variable, not the items of the array.
    // lab:give public static readonly string[] Roles = ["customer", "editor", "admin"];
    public static readonly ImmutableArray<string> Roles = ["customer", "editor", "admin"];
    // lab:end

    /// <summary>The number of roles. An ImmutableArray that was never set counts as empty.</summary>
    public static int Count(ImmutableArray<string> roles)
    {
        // lab:begin Step 6: default(ImmutableArray) has no array inside.
        return roles.IsDefault ? 0 : roles.Length;
        // lab:end
    }

    /// <summary>Price by product code, built once and read a million times. A code that occurs twice is an ArgumentException.</summary>
    public static IReadOnlyDictionary<string, decimal> Prices(IEnumerable<(string Code, decimal Price)> rows)
    {
        // lab:begin Step 7: which collection is made for many reads and no changes?
        return rows.ToFrozenDictionary(r => r.Code, r => r.Price);
        // lab:end
    }
}
