// lab:begin Step 9, from memory: a class Memory with a method TryBuild(text, out number). "build-17" gives true and 17, everything else false and 0.
public static class Memory
{
    public static bool TryBuild(string? text, out int number)
    {
        number = 0;
        return text?.StartsWith("build-", StringComparison.Ordinal) == true && int.TryParse(text["build-".Length..], out number);
    }
}
// lab:end
