using Labs.Checks;

public sealed class FakeServer : IMailServer
{
    public event Action<Mail>? Received;
    public int Listeners => Received?.GetInvocationList().Length ?? 0;
    public void Send(string subject) => Received?.Invoke(new("ana", subject));
}

public static class Limit
{
    public static async Task<Mail> Soon(Task<Mail> task)
    {
        if (await Task.WhenAny(task, Task.Delay(3000)) != task) Check.Fail("WaitFor ends", "it still waits after 3 seconds", "WaitFor");
        return await task;
    }
}

public static class Step1
{
    public static void Run()
    {
        var server = new FakeServer();
        var inbox = new Inbox(server);
        server.Send("one");
        var early = inbox.Mails;
        server.Send("two");
        Check.Sequence(["one", "two"], inbox.Mails.Select(m => m.Subject), "the subjects", "Mails");
        Check.Equal(1, early.Count, "the number of mails in a list from before the second mail", "Mails");
        if (early is IList<Mail> list)
            try { list[0] = new("eve", "changed"); Check.Fail("a cast does not make the list writable", "the first mail could be replaced", "Mails"); } catch (NotSupportedException) { }
    }
}

public static class Step2
{
    public static async Task Run()
    {
        var server = new FakeServer();
        var inbox = new Inbox(server);
        server.Send("Welcome 1"); server.Send("Welcome 2"); server.Send("Invoice");
        Check.Equal("Welcome 1", (await Limit.Soon(inbox.WaitFor(m => m.Subject.StartsWith("Welcome"), TimeSpan.FromSeconds(1)))).Subject, "the first mail that fits and has arrived before the call", "WaitFor");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var server = new FakeServer();
        var inbox = new Inbox(server);
        var invoice = inbox.WaitFor(m => m.Subject == "Invoice", TimeSpan.FromSeconds(20));
        var any = inbox.WaitFor(_ => true, TimeSpan.FromSeconds(20));
        server.Send("Welcome");
        Check.Equal("Welcome", (await Limit.Soon(any)).Subject, "the mail for the caller who takes any", "WaitFor: several callers");
        Check.Equal(false, invoice.IsCompleted, "whether a mail that does not fit ends the wait", "WaitFor");
        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => server.Send("Invoice"))));
        Check.Equal("Invoice", (await Limit.Soon(invoice)).Subject, "the mail that came later, from many threads", "WaitFor");
        Check.Equal(21, inbox.Mails.Count, "the number of mails after 20 threads sent one each", "Mails: several threads");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        var server = new FakeServer();
        var inbox = new Inbox(server);
        server.Send("Welcome");
        var error = await Check.ThrowsAsync<TimeoutException>(() => Limit.Soon(inbox.WaitFor(m => m.Subject == "Invoice", TimeSpan.FromMilliseconds(50))), "waiting for a mail that never comes", "WaitFor");
        Check.That(error.Message.Contains("Welcome"), "a message that names the subjects that arrived", error.Message, "WaitFor");
        using var cancel = new CancellationTokenSource(50);
        await Check.ThrowsAsync<OperationCanceledException>(() => Limit.Soon(inbox.WaitFor(_ => false, TimeSpan.FromMinutes(1), cancel.Token)), "a cancelled wait", "WaitFor");
    }
}

public static class Step5
{
    public static void Run()
    {
        var server = new FakeServer();
        var inbox = new Inbox(server);
        Check.Equal(1, server.Listeners, "the listeners of the server while the inbox is open", "Inbox");
        inbox.Dispose();
        Check.Equal(0, server.Listeners, "the listeners after Dispose", "Dispose");
    }
}
