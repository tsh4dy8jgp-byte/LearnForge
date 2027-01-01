/// <summary>The team that looks after a test. Allowed on classes and methods, once each.</summary>
// lab:begin Step 1: AttributeUsage says where an attribute may stand.
// lab:give public sealed class OwnerAttribute(string team) : Attribute
// lab:give {
// lab:give     public string Team { get; } = team;
// lab:give }
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class OwnerAttribute(string team) : Attribute
{
    public string Team { get; } = team;
}
// lab:end

/// <summary>A known bug. A test may have several: [Bug(17)] [Bug(23, Fixed = true)]. Fixed is false unless it is given.</summary>
// lab:begin Step 2: what is required goes into the constructor, what is optional becomes a property.
// lab:give
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class BugAttribute(int id) : Attribute
{
    public int Id { get; } = id;
    public bool Fixed { get; init; }
}
// lab:end

/// <summary>Opens a connection in its constructor, which is a bad idea. Step 5 must not run it.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class NeedsServerAttribute : Attribute
{
    public static int Created;
    public NeedsServerAttribute(string address) { Created++; Address = address; }
    public string Address { get; }
}
