using Labs.Checks;

public sealed class Watched(string text) : MemoryStream(System.Text.Encoding.UTF8.GetBytes(text))
{
    public bool Closed;
    protected override void Dispose(bool disposing) { Closed = true; base.Dispose(disposing); }
}

public static class Step1
{
    public static void Run()
    {
        var good = new Watched("a\nb");
        Check.Sequence(["a", "b"], Nightly.ReadNames(() => good), "the names", "ReadNames");
        Check.Equal(true, good.Closed, "whether the stream is closed after a good file", "ReadNames");
        var bad = new Watched("a\n\nb");
        Check.Throws<FormatException>(() => Nightly.ReadNames(() => bad), "a file with an empty line", "ReadNames");
        Check.Equal(true, bad.Closed, "whether the stream is closed after a bad file", "ReadNames");
    }
}

public static class Step2
{
    public static void Run() => Check.Sequence([("a", 2), ("b", 1)], Nightly.Count(["a", "b", "a"]).Select(c => (c.Key, c.Value)).Order(), "the numbers for a, b, a", "Count");
}

public static class Step3
{
    public static async Task Run()
    {
        var sent = new List<string>();
        async Task Send(string report) { await Task.Delay(5); if (report.StartsWith("bad")) throw new IOException(report); lock (sent) sent.Add(report); }
        var error = await Check.ThrowsAsync<AggregateException>(() => Nightly.SendAll(["bad 1", "ok", "bad 2"], Send), "sending two reports that fail", "SendAll");
        Check.Sequence(["bad 1", "bad 2"], error.InnerExceptions.Select(e => e.Message).Order(), "the failures", "SendAll");
        Check.Sequence(["ok"], sent, "the reports that were sent", "SendAll");
        await Nightly.SendAll(["ok"], Send);
    }
}

public static class Step4
{
    public static void Run()
    {
        var runner = new Runner();
        var log = new List<string>();
        Nightly.Listen(runner, log.Add, () => runner.Finish("first"));
        runner.Finish("between");
        Nightly.Listen(runner, log.Add, () => runner.Finish("second"));
        Check.Sequence(["first", "second"], log, "the log of two nights", "Listen");
        try { Nightly.Listen(runner, log.Add, () => throw new TimeoutException()); } catch (TimeoutException) { }
        log.Clear();
        runner.Finish("after a failure");
        Check.Sequence([], log, "the log after work that failed", "Listen");
    }
}

public static class Step5
{
    public static void Run()
    {
        using var mail = Nightly.Attachment(["login ok", "pay failed"]);
        Check.Equal(true, mail.CanRead, "whether the mail program can read the stream", "Attachment: who closes it, and when?");
        Check.Equal("login ok|pay failed|", new StreamReader(mail).ReadToEnd().ReplaceLineEndings("|"), "the text of the attachment", "Attachment: when does the text reach the stream?");
    }
}
