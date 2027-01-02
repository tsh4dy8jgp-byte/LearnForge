using System.Diagnostics;

public sealed class GitException(string message) : Exception(message);

/// <summary>
/// Runs Git in one folder. You do not have to change this file.
/// The checks build a real repository in a temporary folder for you. Your own repositories and your settings of Git are never used.
/// </summary>
public sealed class Repo(string folder)
{
    public string Folder => folder;
    public string Read(string file) => File.ReadAllText(Path.Combine(folder, file));
    public void Write(string file, string text) => File.WriteAllText(Path.Combine(folder, file), text);

    /// <summary>Git("switch", "main") is the command git switch main. Returns what Git prints. A failure is a GitException.</summary>
    public string Git(params string[] arguments)
    {
        var (code, output, error) = Run(arguments);
        return code == 0 ? output : throw new GitException($"git {string.Join(' ', arguments)}: {(error.Length > 0 ? error : output)}");
    }

    /// <summary>The same, but false instead of an exception when Git reports a failure.</summary>
    public bool Try(params string[] arguments) => Run(arguments).Code == 0;

    private (int Code, string Output, string Error) Run(string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = folder, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var setting in new[] { "user.name=Learner", "user.email=learner@example.test", "core.autocrlf=false", "commit.gpgsign=false", "advice.detachedHead=false" }) { start.ArgumentList.Add("-c"); start.ArgumentList.Add(setting); }
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        foreach (var name in start.Environment.Keys.Where(k => k.StartsWith("GIT_", StringComparison.Ordinal)).ToArray()) start.Environment.Remove(name);
        start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        start.Environment["GIT_CONFIG_GLOBAL"] = Path.Combine(folder, ".git", "no-settings");
        start.Environment["GIT_CEILING_DIRECTORIES"] = Path.GetDirectoryName(folder);
        start.Environment["GIT_EDITOR"] = "true";
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        using var git = Process.Start(start)!;
        git.StandardInput.Close();
        var error = git.StandardError.ReadToEndAsync();
        var output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        return (git.ExitCode, output.Trim(), error.Result.Trim());
    }
}
