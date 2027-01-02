namespace Labs.Engine;

public sealed record CompileError(
    string Id,
    string Message,
    string File,
    int Line)
{
    public override string ToString() => $"{File}({Line}): error {Id}: {Message}";
}
