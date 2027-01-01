using System.Globalization;
using System.Reflection;

public static class Discovery
{
    /// <summary>The names of all public instance methods with [Spec], inherited ones too, in alphabetical order.</summary>
    public static string[] Specs(Type type)
    {
        // lab:begin Step 1: GetMethods needs to know which methods you mean.
        return type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.IsDefined(typeof(SpecAttribute))).Select(m => m.Name).Order(StringComparer.Ordinal).ToArray();
        // lab:end
    }

    /// <summary>The classes that a runner can use: they have a spec, and "new" works without arguments. In the order of their names.</summary>
    public static Type[] Classes(Assembly assembly)
    {
        // lab:begin Step 2: leave out abstract classes, open generic ones, and those without a public constructor without parameters.
        return assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false } && t.GetConstructor(Type.EmptyTypes) is not null && Specs(t).Length > 0)
            .OrderBy(t => t.FullName, StringComparer.Ordinal).ToArray();
        // lab:end
    }

    /// <summary>Creates an object, calls the method, and disposes the object if it can be disposed. The caller sees the original exception.</summary>
    public static void Invoke(Type type, string method)
    {
        // lab:begin Steps 3 and 4: Invoke wraps the exception of the method, unless you ask it not to.
        var target = Activator.CreateInstance(type)!;
        try { type.GetMethod(method)!.Invoke(target, BindingFlags.DoNotWrapExceptions, null, null, null); }
        finally { (target as IDisposable)?.Dispose(); }
        // lab:end
    }

    /// <summary>Reads a private field, also one that a base class declares. An unknown name is a MissingFieldException that names it.</summary>
    public static T Private<T>(object target, string field)
    {
        // lab:begin Step 5: a type does not show the private fields of its base class.
        for (var type = target.GetType(); type is not null; type = type.BaseType)
            if (type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is { } found)
                return (T)found.GetValue(target)!;
        throw new MissingFieldException(target.GetType().Name, field);
        // lab:end
    }

    /// <summary>
    /// Sets properties from texts, as from a data file. Works for string, numbers, bool, enums, and their nullable forms, where an empty text is null.
    /// A name without a public setter is an ArgumentException that contains the name.
    /// </summary>
    public static void Fill(object target, IReadOnlyDictionary<string, string> values)
    {
        // lab:begin Step 6: convert each text to the type of its property, without the culture of this computer.
        foreach (var (name, text) in values)
        {
            var property = target.GetType().GetProperty(name);
            if (property?.SetMethod is not { IsPublic: true }) throw new ArgumentException($"{target.GetType().Name} has no property {name} that can be set.");
            var nullable = Nullable.GetUnderlyingType(property.PropertyType);
            var type = nullable ?? property.PropertyType;
            property.SetValue(target, nullable is not null && text == "" ? null
                : type.IsEnum ? Enum.Parse(type, text)
                : Convert.ChangeType(text, type, CultureInfo.InvariantCulture));
        }
        // lab:end
    }

    /// <summary>A delegate that reads a property directly. Creating it is slow, calling it is as fast as normal code.</summary>
    public static Func<T, TValue> Getter<T, TValue>(string property)
    {
        // lab:begin Step 7: make a delegate from the get method, instead of calling GetValue each time.
        return typeof(T).GetProperty(property)!.GetMethod!.CreateDelegate<Func<T, TValue>>();
        // lab:end
    }
}
