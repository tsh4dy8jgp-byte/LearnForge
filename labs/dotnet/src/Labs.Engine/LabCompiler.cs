using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;

namespace Labs.Engine;

/// <summary>Compiles in memory, which takes a fraction of the time of "dotnet build". It never runs what it compiles.</summary>
public sealed class LabCompiler
{
    private const string Usings = """
        global using global::System;
        global using global::System.Collections.Generic;
        global using global::System.IO;
        global using global::System.Linq;
        global using global::System.Net.Http;
        global using global::System.Threading;
        global using global::System.Threading.Tasks;
        """;
    private static readonly CSharpParseOptions Parse = new(LanguageVersion.CSharp14);
    private readonly ImmutableArray<MetadataReference> references;

    public LabCompiler(RunnerLocation runner) =>
        references = File.ReadAllLines(runner.References).Where(line => line.Length > 0)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)).ToImmutableArray();

    public static SyntaxTree Tree(SourceFile file) => CSharpSyntaxTree.ParseText(SourceText.From(file.Text, Encoding.UTF8), Parse, file.Path);

    /// <summary>check.cs holds one class per step. The others are left out, because they may need code that is not written yet.</summary>
    public static SyntaxTree OnlyStep(SyntaxTree check, int step)
    {
        var root = (CompilationUnitSyntax)check.GetRoot();
        var others = root.Members.OfType<ClassDeclarationSyntax>()
            .Where(c => c.Identifier.Text.StartsWith("Step", StringComparison.Ordinal) && int.TryParse(c.Identifier.Text[4..], out var number) && number != step);
        return check.WithRootAndOptions(root.RemoveNodes(others, SyntaxRemoveOptions.KeepNoTrivia)!, check.Options);
    }

    public CompileOutcome Compile(IEnumerable<SyntaxTree> trees, string output, bool program = false)
    {
        var compilation = CSharpCompilation.Create(Path.GetFileNameWithoutExtension(output),
            trees.Append(Tree(new("usings.cs", Usings))), references,
            new CSharpCompilationOptions(program ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary,
                optimizationLevel: OptimizationLevel.Debug, nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: true));
        EmitResult result;
        using (var assembly = File.Create(output))
        using (var symbols = File.Create(Path.ChangeExtension(output, ".pdb")))
            result = compilation.Emit(assembly, symbols, options: new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb));
        return new(result.Success ? output : null, result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(Error).ToArray());
    }

    private static CompileError Error(Diagnostic diagnostic)
    {
        var place = diagnostic.Location.GetLineSpan();
        return new(diagnostic.Id, diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture),
            Path.GetFileName(place.Path ?? ""), place.StartLinePosition.Line + 1);
    }
}
