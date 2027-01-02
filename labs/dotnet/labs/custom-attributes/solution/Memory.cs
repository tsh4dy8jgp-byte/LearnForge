// lab:begin Step 9, from memory: an attribute [Feature(name)] for methods, and a class Memory with a method FeatureOf(method) that reads it.
using System.Reflection;

[AttributeUsage(AttributeTargets.Method)]
public sealed class FeatureAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}

public static class Memory
{
    public static string FeatureOf(MethodInfo method) => method.GetCustomAttribute<FeatureAttribute>()?.Name ?? "none";
}
// lab:end
