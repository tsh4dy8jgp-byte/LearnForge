using System.Diagnostics;
using System.Text;

namespace Labs.Engine;

/// <summary>
/// Runs the runner with a time limit and stops everything it started when it ends. This protects against endless loops
/// and forgotten processes. It is not a sandbox: the code has the same rights as the person who runs it.
/// </summary>
public sealed class IsolatedProcess(RunnerLocation runner)
{
    public async Task<RunOutcome> Run(string[] arguments, string folder, TimeSpan limit, IReadOnlyDictionary<string, string>? environment = null, CancellationToken cancel = default)
    {
        var start = new ProcessStartInfo(runner.Host)
        {
            WorkingDirectory = folder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments.Prepend(runner.Program)) start.ArgumentList.Add(argument);
        start.Environment["DOTNET_ROLL_FORWARD"] = "Major";
        start.Environment["DOTNET_gcServer"] = "0";
        start.Environment["PACT_DO_NOT_TRACK"] = "true"; // Pact would report its use to its makers.
        foreach (var (name, value) in environment ?? new Dictionary<string, string>()) start.Environment[name] = value;

        using var process = Process.Start(start)!;
        using var family = ProcessFamily.Of(process);
        var output = Collect(process.StandardOutput);
        var errors = Collect(process.StandardError);
        // The runner waits for this line, so nothing it starts can escape the family.
        await process.StandardInput.WriteLineAsync("go");
        process.StandardInput.Close();

        var timedOut = false;
        using var timer = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timer.CancelAfter(limit);
        try { await process.WaitForExitAsync(timer.Token); }
        catch (OperationCanceledException) { timedOut = !cancel.IsCancellationRequested; }
        family.Stop();
        await process.WaitForExitAsync(CancellationToken.None);
        cancel.ThrowIfCancellationRequested();
        return new(process.ExitCode, timedOut, await output, await errors);
    }

    /// <summary>Reads to the end but keeps only the start, so a loop that prints cannot fill the memory.</summary>
    private static async Task<string> Collect(StreamReader reader)
    {
        const int Most = 20_000;
        var text = new StringBuilder();
        var buffer = new char[4096];
        while (await reader.ReadAsync(buffer) is var count and > 0)
            if (text.Length < Most) text.Append(buffer, 0, Math.Min(count, Most - text.Length));
        return text.ToString().ReplaceLineEndings("\n").TrimEnd('\n');
    }
}
