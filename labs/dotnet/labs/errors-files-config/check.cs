using System.Net;
using System.Xml.Linq;
using Labs.Checks;
using Microsoft.Extensions.Configuration;

public static class Step1
{
    public static void Run()
    {
        Check.Equal("live", Errors.Ask(() => "live", "old"), "the answer when the service works", "Ask");
        Check.Equal("old", Errors.Ask(() => throw new HttpRequestException("busy", null, HttpStatusCode.ServiceUnavailable), "old"), "the answer when the service says 503", "Ask: the condition after when");
        var original = new HttpRequestException("broken", null, HttpStatusCode.InternalServerError);
        var seen = Check.Throws<HttpRequestException>(() => Errors.Ask(() => throw original, "old"), "what the caller sees for a 500", "Ask: which exceptions does your catch take?");
        Check.That(ReferenceEquals(original, seen), "the same exception object", "another one", "Ask: an exception that you do not handle needs no code");
        Check.Throws<InvalidOperationException>(() => Errors.Ask(() => throw new InvalidOperationException("bug"), "old"), "what the caller sees for a bug", "Ask: which exceptions does your catch take?");
    }
}

public static class Step2
{
    public static void Run()
    {
        var cause = new TimeoutException("no answer");
        var error = Check.Throws<SetupException>(() => Errors.Prepare("database", () => throw cause), "a part that fails", "Prepare");
        Check.Equal("Setup failed: database", error.Message, "the message", "Prepare: name the part");
        Check.That(ReferenceEquals(cause, error.InnerException), "the original exception as InnerException", Check.Show(error.InnerException?.GetType().Name), "Prepare: do not lose the cause");
        var nested = Check.Throws<SetupException>(() => Errors.Prepare("shop", () => Errors.Prepare("database", () => throw cause)), "a part inside another part", "Prepare");
        Check.Equal("Setup failed: database", nested.Message, "the message for a part inside another part", "Prepare: a SetupException already says what failed");
    }
}

public static class Step3
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void DeepInside() => throw new InvalidOperationException("wrong price");

    public static void Run()
    {
        var log = new List<string>();
        var error = Check.Throws<InvalidOperationException>(() => Errors.Logged(DeepInside, log), "what the caller sees", "Logged: the exception must continue");
        Check.Sequence(["wrong price"], log, "the log", "Logged");
        Check.That(error.StackTrace!.Contains(nameof(DeepInside)), "a stack trace that still names the method that failed", "a stack trace that starts in Logged", "Logged: how do you let the exception continue?");
    }
}

public static class Step4
{
    public static void Run()
    {
        string path;
        using (var folder = new TempFolder())
        {
            path = folder.Path;
            Check.That(Directory.Exists(path), "the folder exists inside the using block", "it does not", "TempFolder: the constructor");
            Directory.CreateDirectory(Path.Combine(path, "inner"));
            File.WriteAllText(Path.Combine(path, "inner", "a.txt"), "x");
            folder.Dispose();
            Check.That(!Directory.Exists(path), "the folder is gone after Dispose, with everything in it", "it still exists", "TempFolder.Dispose");
        }
    }
}

public static class Step5
{
    private sealed class Spy : IDisposable { public int Disposed; public void Dispose() => Disposed++; }

    public static void Run()
    {
        var (first, second) = (new Spy(), new Spy());
        var both = Resources.OpenBoth(() => first, () => second);
        Check.That(ReferenceEquals(both.First, first) && ReferenceEquals(both.Second, second), "both resources", "something else", "OpenBoth");
        Check.Equal((0, 0), (first.Disposed, second.Disposed), "how often both were disposed when all went well", "OpenBoth: the caller still needs them");
        Check.Throws<TimeoutException>(() => Resources.OpenBoth(() => first, () => throw new TimeoutException()), "what the caller sees when the second cannot be opened", "OpenBoth");
        Check.Equal(1, first.Disposed, "how often the first was disposed when the second failed", "OpenBoth: nobody else has a reference to the first one");
    }
}

public static class Step6
{
    public static void Run()
    {
        using var application = new FileStream("app.log", FileMode.Create, FileAccess.Write, FileShare.Read);
        application.Write("started\n"u8);
        application.Flush();
        string text;
        try { text = Resources.ReadLive("app.log"); }
        catch (IOException error) { Check.Fail("the text of a log that is still open for writing", $"IOException: {error.Message.Split('\'')[0].Trim()}", "ReadLive: FileShare says what you allow others to do"); return; }
        Check.Equal("started\n", text, "the text of a log that is still open for writing", "ReadLive");
        // Linux and macOS let a second reader in, whatever it refuses to share. There, only the source shows the fault that Windows would report.
        if (!OperatingSystem.IsWindows())
            Check.That(Check.Source("Resources.cs").Contains("FileShare.ReadWrite"), "a file that is opened so that others may write, as Windows requires", "a file that refuses a writer. It works on this system and fails on Windows", "ReadLive: FileShare says what you allow others to do");
        application.Write("ready\n"u8);
    }
}

public static class Step7
{
    public static void Run()
    {
        File.WriteAllText("testsettings.json", """{ "BaseUrl": "https://local.test", "TimeoutSeconds": 10, "Headless": false }""");
        File.WriteAllText("testsettings.staging.json", """{ "BaseUrl": "https://staging.test", "TimeoutSeconds": 20 }""");
        var folder = Directory.GetCurrentDirectory();
        Check.Equal("https://local.test", Settings.Read(folder, "laptop")["BaseUrl"], "BaseUrl for an environment without a file of its own", "Read: that file is optional");
        var staging = Settings.Read(folder, "staging");
        Check.Equal("https://staging.test", staging["BaseUrl"], "BaseUrl for staging", "Read: the order of the sources");
        Check.Equal("False", staging["Headless"], "Headless for staging, which only the first file sets", "Read: sources are merged key by key");
        Environment.SetEnvironmentVariable("TEST_TimeoutSeconds", "99");
        Check.Equal("99", Settings.Read(folder, "staging")["TimeoutSeconds"], "TimeoutSeconds when TEST_TimeoutSeconds is set", "Read: environment variables with the prefix TEST_ have the highest priority");
    }
}

public static class Step8
{
    private static IConfiguration Of(params (string, string?)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.Select(v => KeyValuePair.Create(v.Item1, v.Item2))).Build();

    public static void Run()
    {
        var settings = Settings.Bind(Of(("BaseUrl", "https://shop.test"), ("TimeoutSeconds", "5")));
        Check.Equal(("https://shop.test", 5, true), (settings.BaseUrl, settings.TimeoutSeconds, settings.Headless), "the bound settings", "Bind: what the configuration does not name keeps its default");
        foreach (var bad in new[] { null, "", "shop.test", "/api" })
        {
            var error = Check.Throws<InvalidOperationException>(() => Settings.Bind(bad is null ? Of() : Of(("BaseUrl", bad))), $"Bind with BaseUrl {Check.Show(bad)}", "Bind: check the value before the first test uses it");
            Check.That(error.Message.Contains("BaseUrl"), "a message that names the key BaseUrl", error.Message, "Bind: the reader wants to know what to fix");
        }
    }
}

public static class Step9
{
    public static void Run()
    {
        var root = XDocument.Load("ci.runsettings").Root!;
        Check.Equal("RunSettings", root.Name.LocalName, "the root element", "ci.runsettings");
        string? Value(string path) => path.Split('/').Aggregate((XElement?)root, (e, name) => e?.Element(name))?.Value.Trim();
        Check.Equal("4", Value("NUnit/NumberOfTestWorkers"), "the value of NumberOfTestWorkers in the section NUnit", "ci.runsettings: each runner has a section of its own, and names are case-sensitive");
        Check.Equal("600000", Value("RunConfiguration/TestSessionTimeout"), "the value of TestSessionTimeout in the section RunConfiguration", "ci.runsettings: the unit is milliseconds");
        var parameter = root.Element("TestRunParameters")?.Elements("Parameter").FirstOrDefault(p => (string?)p.Attribute("name") == "environment");
        Check.Equal("staging", (string?)parameter?.Attribute("value"), "the value of the parameter environment", "ci.runsettings: TestRunParameters holds Parameter elements with a name and a value");
    }
}

public static class Step10
{
    public static void Run()
    {
        var parent = Path.Combine(Directory.GetCurrentDirectory(), "artifacts");
        string file;
        using (var passed = new ArtifactFolder(parent, "Login: wrong password?"))
        {
            Check.Equal(Path.Combine(parent, "Login__wrong_password_"), passed.Path, "the path of the folder", "ArtifactFolder: characters that are not allowed");
            file = passed.Save("page.html", "<p>");
            Check.That(File.Exists(file) && File.ReadAllText(file) == "<p>", "Save writes the text and returns the path", Check.Show(file), "Save");
            foreach (var bad in new[] { "../x", "a/b", "..", "", "a\\b" })
                Check.Throws<ArgumentException>(() => passed.Save(bad, "x"), $"Save({Check.Show(bad)})", "Save: a name must not leave the folder, on any system");
        }
        Check.That(!File.Exists(file), "no files after Dispose when nobody called Keep", "the file still exists", "Dispose");
        var failed = new ArtifactFolder(parent, "pay");
        failed.Save("log.txt", "1");
        failed.Keep();
        failed.Dispose();
        failed.Dispose();
        Check.That(File.Exists(Path.Combine(failed.Path, "log.txt")), "the files after Keep and Dispose", "they are gone", "Keep");
        Check.Throws<ObjectDisposedException>(() => failed.Save("late.txt", "x"), "Save after Dispose", "Save");
        using var second = new ArtifactFolder(parent, "pay");
        using var third = new ArtifactFolder(parent, "pay");
        Check.Equal(("pay-2", "pay-3"), (Path.GetFileName(second.Path), Path.GetFileName(third.Path)), "the names of the next two folders for the same test", "ArtifactFolder: a folder that already exists");
    }
}

public static class Step11
{
    public static void Run()
    {
        var calls = 0;
        Check.Equal(1, Memory.Optional(() => ++calls, 9), "one successful read", "Optional: invoke the loader once");
        Check.Equal(1, calls, "calls", "Optional");
        Check.Equal("local", Memory.Optional(() => throw new FileNotFoundException(), "local"), "the missing file fallback", "Optional");
        var failure = new IOException("storage unavailable");
        var caught = Check.Throws<IOException>(() => Memory.Optional(() => throw failure, 7), "a storage error", "Optional: distinguish missing files from other I/O errors");
        Check.That(ReferenceEquals(caught, failure), "the original error", "a replacement", "Optional: keep the cause");
    }
}
