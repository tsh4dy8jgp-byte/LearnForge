/// <summary>Two changes of Discount.cs that are wrong, and that AiTests.txt does not notice.</summary>
public static class Breaks
{
    public static readonly (string Find, string Replace)[] Survivors =
    [
        // lab:begin Step 6: ("text in Discount.cs", "what stands there instead"). Change a number, a comparison or a result.
        // lab:give
        new("total >= 20_000", "total > 20_000"),
        new("? 5 : 0", "? 5 : 1"),
        // lab:end
    ];
}
