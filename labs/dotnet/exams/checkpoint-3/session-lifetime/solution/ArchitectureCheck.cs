using System.Reflection;

/// <summary>Enforces that *Tests types depend on Drivers rather than raw transport or storage types.</summary>
public static class ArchitectureCheck
{
    private static readonly HashSet<string> Forbidden = new(StringComparer.Ordinal)
    {
        "HttpTransport",
        "RawStore"
    };

    private static bool IsForbidden(string memberType) => Forbidden.Contains(memberType);

    public static string[] Violations(Assembly assembly)
    {
        // lab:begin Step 3: inspect *Tests types' constructors and fields for Forbidden dependencies and return sorted 'TypeName->DependencyName'.
        // lab:give return [];
        var violations = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var type in assembly.GetTypes().Where(t => t.Name.EndsWith("Tests", StringComparison.Ordinal)))
        {
            foreach (var ctor in type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                foreach (var param in ctor.GetParameters())
                {
                    var memberType = param.ParameterType.Name;
                    if (IsForbidden(memberType))
                        violations.Add($"{type.Name}->{memberType}");
                }
            }

            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
            {
                var memberType = field.FieldType.Name;
                if (IsForbidden(memberType))
                    violations.Add($"{type.Name}->{memberType}");
            }
        }

        return violations.ToArray();
        // lab:end
    }
}
