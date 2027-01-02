// lab:begin Step 11, from memory. Write Memory.Optional(load, fallback) for a parameterless loader and fallback of any result type. Invoke the loader once. Use the fallback for FileNotFoundException and let every other error reach the caller unchanged.
public static class Memory
{
    public static T Optional<T>(Func<T> load, T fallback)
    {
        try { return load(); }
        catch (FileNotFoundException) { return fallback; }
    }
}
// lab:end
