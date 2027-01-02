public static class Unique
{
    public static string Email(string name)
    {
        // lab:begin Step 3: several computers write into the same test environment.
        return $"{name}+{Guid.NewGuid().ToString("N")[..12]}@shop.test";
        // lab:end
    }
}
