using System.ComponentModel;
using System.Diagnostics;

namespace Labs.Checks;

/// <summary>
/// One MongoDB for all steps, in a container that ends by itself after half an hour. Where that is not possible the step is skipped,
/// with the reason and the command that helps.
/// </summary>
public static class MongoContainer
{
    public const string Image = "docker.io/library/mongo:8.0";
    private const string Name = "learnforge-labs-mongo";

    /// <summary>The address of the server. LAB_MONGO names a server that you run yourself; its databases lab_* are deleted.</summary>
    public static string Address()
    {
        if (Environment.GetEnvironmentVariable("LAB_MONGO") is { Length: > 0 } own) return own;
        var tool = new[] { Environment.GetEnvironmentVariable("LAB_CONTAINERS"), "docker", "podman" }.FirstOrDefault(t => t is { Length: > 0 } && Run(t, "--version").Code == 0);
        if (tool is null) Check.Skip("This step needs MongoDB, which runs in a container. Neither docker nor podman was found.");
        if (Run(tool, "ps") is { Code: not 0 }) Check.Skip($"This step needs MongoDB. {Path.GetFileNameWithoutExtension(tool)} is installed, but it is not running.");
        if (Run(tool, "image", "inspect", Image) is { Code: not 0 }) Check.Skip($"This step needs MongoDB. Download it once with: {Path.GetFileNameWithoutExtension(tool)} pull {Image}");

        // Steps run at the same time. Only one of them may start the container.
        using var turn = Turn();
        if (Port(tool) is { } running) return running;
        Run(tool, "rm", "-f", Name);
        var started = Run(tool, "run", "-d", "--rm", "--name", Name, "-p", "127.0.0.1::27017", Image, "timeout", "1800", "mongod", "--bind_ip_all");
        for (var i = 0; i < 20 && started.Code == 0; i++)
        {
            if (Port(tool) is { } port) return port;
            Thread.Sleep(250);
        }
        Check.Skip($"This step needs MongoDB, but its container did not start. {started.Text.Split('\n')[0]}");
        return "";
    }

    private static string? Port(string tool) =>
        Run(tool, "port", Name, "27017") is { Code: 0, Text: { Length: > 0 } text } ? "mongodb://127.0.0.1:" + text.Split('\n')[0].Trim().Split(':')[^1] : null;

    private static FileStream Turn()
    {
        while (true)
            try { return new FileStream(Path.Combine(Path.GetTempPath(), Name + ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { Thread.Sleep(100); }
    }

    private static (int Code, string Text) Run(string tool, params string[] arguments)
    {
        var start = new ProcessStartInfo(tool) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        try
        {
            using var process = Process.Start(start)!;
            var errors = process.StandardError.ReadToEndAsync();
            var text = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            return (process.ExitCode, process.ExitCode == 0 ? text : errors.Result.Trim());
        }
        catch (Win32Exception) { return (-1, ""); }
    }
}
