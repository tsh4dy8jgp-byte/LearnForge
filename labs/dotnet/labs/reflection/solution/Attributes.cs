/// <summary>Marks a method as a test of the small runner in this lab.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class SpecAttribute : Attribute;

/// <summary>Marks a method that runs before every spec of its class.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class BeforeAttribute : Attribute;
