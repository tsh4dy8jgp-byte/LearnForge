// lab:begin Step 9, from memory: a class Memory with a generic method Marked<T>(type). It returns (string Method, T Mark) for each public method with the attribute T.
using System.Reflection;

public static class Memory
{
    public static List<(string Method, T Mark)> Marked<T>(Type type) where T : Attribute
    {
        var marked = new List<(string Method, T Mark)>();
        foreach (var method in type.GetMethods().OrderBy(m => m.Name, StringComparer.Ordinal))
            if (method.GetCustomAttribute<T>() is { } mark) marked.Add((method.Name, mark));
        return marked;
    }
}
// lab:end
