using System.Reflection;

public enum Verdict { Passed, Failed, Invalid }

public sealed record SpecResult(string Class, string Method, Verdict Verdict, string Message = "");

/// <summary>
/// Runs every spec of some classes.
/// - Run(types) returns one result for each method with [Spec], class by class in the given order, and by method name within a class.
/// - Every spec gets a new object. Methods with [Before] run first on this object, those of a base class before those of a derived class.
/// - A spec that returns a Task is finished when its task is finished.
/// - An exception in the constructor, in a [Before] method or in the spec is Failed, with the message of the original exception. After a
///   failed [Before] the spec does not run.
/// - An object that can be disposed is always disposed. An exception there makes a passed spec Failed, but never hides an earlier message.
/// - A spec that is not public, or has parameters, is Invalid with the message "must be public" or "must not have parameters".
/// </summary>
public static class MiniRunner
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give
    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static async Task<IReadOnlyList<SpecResult>> Run(params Type[] types)
    {
        var results = new List<SpecResult>();
        foreach (var type in types)
            foreach (var spec in type.GetMethods(All).Where(m => m.IsDefined(typeof(SpecAttribute))).OrderBy(m => m.Name, StringComparer.Ordinal))
                results.Add(!spec.IsPublic ? new(type.Name, spec.Name, Verdict.Invalid, "must be public")
                    : spec.GetParameters().Length > 0 ? new(type.Name, spec.Name, Verdict.Invalid, "must not have parameters")
                    : await RunOne(type, spec));
        return results;
    }

    private static async Task<SpecResult> RunOne(Type type, MethodInfo spec)
    {
        object? target = null;
        string? message = null;
        try
        {
            target = type.GetConstructor(Type.EmptyTypes)!.Invoke(BindingFlags.DoNotWrapExceptions, null, null, null);
            foreach (var before in Befores(type)) await Call(target, before);
            await Call(target, spec);
        }
        catch (Exception error) { message = error.Message; }
        try { (target as IDisposable)?.Dispose(); }
        catch (Exception error) { message ??= error.Message; }
        return new(type.Name, spec.Name, message is null ? Verdict.Passed : Verdict.Failed, message ?? "");
    }

    private static IEnumerable<MethodInfo> Befores(Type type)
    {
        var line = new Stack<Type>();
        for (var t = type; t is not null; t = t.BaseType) line.Push(t);
        return line.SelectMany(t => t.GetMethods(All | BindingFlags.DeclaredOnly)).Where(m => m.IsDefined(typeof(BeforeAttribute), inherit: false));
    }

    private static async Task Call(object target, MethodInfo method)
    {
        if (method.Invoke(target, BindingFlags.DoNotWrapExceptions, null, null, null) is Task task) await task;
    }
    // lab:end
}
