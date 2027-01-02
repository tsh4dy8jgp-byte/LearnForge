/// <summary>Helpers of the suite read the signed-in user from here.</summary>
public static class Current
{
    // lab:begin Step 3: every test needs its own value.
    // lab:give public static string? User { get; set; }
    private static readonly AsyncLocal<string?> user = new();
    public static string? User { get => user.Value; set => user.Value = value; }
    // lab:end
}
