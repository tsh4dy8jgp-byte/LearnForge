using System.Reflection;
using System.Text;
using System.Text.Json;
using Xunit.Runner.InProc.SystemConsole;

namespace Labs.Checks;

/// <summary>Runs xUnit tests inside this process. The runner reports one line of JSON for each event.</summary>
public static class XunitSuite
{
    /// <param name="threads">How many test collections may run at the same time. The number does not depend on the computer.</param>
    public static async Task<IReadOnlyList<TestRun>> Run(Assembly assembly, IEnumerable<Type>? classes = null, int threads = 4)
    {
        string[] arguments = ["-automated", "-maxThreads", threads.ToString(), .. (classes ?? []).SelectMany(c => new[] { "-class", c.FullName! })];
        using var runner = new ConsoleRunner(arguments, assembly);
        var lines = new Lines();
        await runner.EntryPoint(TextReader.Null, lines);

        var names = new Dictionary<string, string>();
        var results = new List<TestRun>();
        foreach (var line in lines.All().Where(l => l.StartsWith('{')))
        {
            using var message = JsonDocument.Parse(line);
            var root = message.RootElement;
            string Text(string name) => root.TryGetProperty(name, out var value) ? value.ToString() : "";
            string First(string name) => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array && value.GetArrayLength() > 0 ? value[0].ToString() : "";
            switch (Text("$type"))
            {
                case "test-starting": names[Text("TestUniqueID")] = Text("TestDisplayName"); break;
                case "test-passed": results.Add(new(names[Text("TestUniqueID")], TestOutcome.Passed, null)); break;
                case "test-failed": results.Add(new(names[Text("TestUniqueID")], TestOutcome.Failed, First("Messages"))); break;
                case "test-skipped": results.Add(new(names[Text("TestUniqueID")], TestOutcome.Skipped, Text("Reason"))); break;
                case "test-class-cleanup-failure" or "test-collection-cleanup-failure" or "test-assembly-cleanup-failure" or "error":
                    results.Add(new("the cleanup of the suite", TestOutcome.Failed, First("Messages"))); break;
            }
        }
        return results;
    }

    private sealed class Lines : TextWriter
    {
        private readonly StringBuilder text = new();
        public override Encoding Encoding => Encoding.UTF8;
        public override void Write(char value) { lock (text) text.Append(value); }
        public override void Write(string? value) { lock (text) text.Append(value); }
        public override void WriteLine(string? value) { lock (text) text.Append(value).Append('\n'); }
        public string[] All() { lock (text) return text.ToString().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries); }
    }
}
