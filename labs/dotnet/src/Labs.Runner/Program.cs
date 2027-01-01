using System.Globalization;
using System.Text.Json;
using Labs.Checks;
using Labs.Runner;

// Runs one thing in its own process: a step of a lab, a set of NUnit tests, or a small program.
//   step  <assembly> <class> <report>
//   tests <assembly> <report>
//   main  <assembly>
ProcessFamily.LeadOwnGroup();
if (Console.ReadLine() != "go") return 2; // The engine first makes sure that it can stop this process and its children.
Console.OutputEncoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false); // Windows would replace "…" and "é".

// The same result on every computer. A lab about cultures sets its own.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

var assembly = System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
if (args[0] == "main")
{
    var entry = assembly.EntryPoint!;
    try
    {
        entry.Invoke(null, entry.GetParameters().Length == 0 ? null : [Array.Empty<string>()]);
        return 0;
    }
    catch (System.Reflection.TargetInvocationException error) when (error.InnerException is { } inner)
    {
        Console.Out.Flush();
        Console.Error.WriteLine($"{inner.GetType().Name}: {inner.Message}");
        return 1;
    }
}
var report = args[0] == "step" ? await StepHost.Run(assembly, args[2]) : await TestHost.Run(assembly);
Console.Out.Flush();
File.WriteAllText(args[^1], JsonSerializer.Serialize(report));
// Threads that the learner's code left behind must not keep this process alive.
Environment.Exit(0);
return 0;
