using System.Reflection;

public static class Metadata
{
    /// <summary>The team of a test. An owner on the method wins over one on its class. Without any it is null.</summary>
    public static string? Team(MethodInfo test)
    {
        // lab:begin Step 3: ask the method first, then the class it belongs to.
        return (test.GetCustomAttribute<OwnerAttribute>() ?? test.ReflectedType?.GetCustomAttribute<OwnerAttribute>())?.Team;
        // lab:end
    }

    /// <summary>The numbers of all bugs that are not fixed, of the method and of its class, sorted and without repetition.</summary>
    public static int[] OpenBugs(MethodInfo test)
    {
        // lab:begin Step 4: GetCustomAttribute fails when there are two.
        return test.GetCustomAttributes<BugAttribute>().Concat(test.ReflectedType!.GetCustomAttributes<BugAttribute>())
            .Where(b => !b.Fixed).Select(b => b.Id).Distinct().Order().ToArray();
        // lab:end
    }

    /// <summary>The address in [NeedsServer("...")], or null. The constructor of the attribute must not run.</summary>
    public static string? ServerAddress(MethodInfo test)
    {
        // lab:begin Step 5: GetCustomAttributesData reads what is written, without creating anything.
        return test.GetCustomAttributesData().FirstOrDefault(d => d.AttributeType == typeof(NeedsServerAttribute))?.ConstructorArguments[0].Value as string;
        // lab:end
    }

    /// <summary>The names of the public test methods of a class that have no owner at all. A build can fail when there are any.</summary>
    public static string[] WithoutOwner(Type type)
    {
        // lab:begin Step 6: use Team, and only methods that this class or its own base classes declare, not those of object.
        return type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.DeclaringType != typeof(object) && !m.IsSpecialName && Team(m) is null).Select(m => m.Name).Order(StringComparer.Ordinal).ToArray();
        // lab:end
    }
}
