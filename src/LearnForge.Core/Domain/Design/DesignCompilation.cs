namespace LearnForge.Core;

public sealed record DesignCompilation(
    CourseDesign? Design,
    Diagnostic[] Diagnostics,
    string Hash)
{
    public bool Success => Design is not null && Diagnostics.Length == 0;
}
