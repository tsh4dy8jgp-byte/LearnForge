namespace Shop.TestKit;

/// <summary>Names for test data.</summary>
public static class Names
{
    /// <summary>A name that no other test uses, such as "user-3f2a91c4".</summary>
    public static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid().ToString("N")[..8]}";
}
