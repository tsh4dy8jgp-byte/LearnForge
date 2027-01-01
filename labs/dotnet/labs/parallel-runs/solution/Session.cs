/// <summary>Page objects read the signed-in user from here.</summary>
public static class Session
{
    // lab:begin Step 1: one value for the whole program is one too few.
    // lab:give public static string? User { get; set; }
    private static readonly AsyncLocal<string?> user = new();
    public static string? User { get => user.Value; set => user.Value = value; }
    // lab:end
}
