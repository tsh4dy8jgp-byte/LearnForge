using Labs.Checks;
using Microsoft.Extensions.Time.Testing;
using NUnit.Framework;
using NUnit.Framework.Internal;
using Check = Labs.Checks.Check;

public static class Catch
{
    /// <summary>What an assertion says, without touching the test that runs around it.</summary>
    public static AssertionException? Failure(Action action)
    {
        using (new TestExecutionContext.IsolatedContext())
        {
            try { action(); return null; } catch (AssertionException error) { return error; }
        }
    }
}

public static class Step1
{
    public static void Run()
    {
        Check.That(Catch.Failure(() => OrderAssert.IsPaid(new Order(1, "paid", []))) is null, "a paid order passes", "it fails", "IsPaid");
        Check.Equal("order 7 should be paid, but is open. Last event: card declined", Catch.Failure(() => OrderAssert.IsPaid(new Order(7, "open", ["created", "card declined"])))?.Message.Trim() ?? "no failure",
            "the message with the state that it has, and its Last event", "IsPaid");
        Check.Equal("order 8 should be paid, but is new. Last event: none", Catch.Failure(() => OrderAssert.IsPaid(new Order(8, "new", [])))?.Message.Trim() ?? "no failure", "the message for an order without events", "IsPaid");
    }
}

public static class Step2
{
    public static void Run()
    {
        var basket = new List<string> { "tea" };
        Check.That(Catch.Failure(() => Expect.True(basket.Count == 1)) is null, "a true condition passes", "it fails", "Expect.True");
        Check.Equal("basket.Count == 2 is false", Catch.Failure(() => Expect.True(basket.Count == 2))?.Message.Trim() ?? "no failure", "the text of the expression in the message", "Expect.True: the compiler knows the text of the argument");
    }
}

public static class Step3
{
    public static void Run()
    {
        var error = Catch.Failure(Login) ?? throw new NotImplementedException();
        var top = error.StackTrace!.Split('\n').Select(l => l.Trim()).First(l => l.Length > 0 && !l.Contains("NUnit."));
        Check.That(top.Contains("Login"), "the top of the stack trace is the test: Login", top.Split(" in ")[0], "Expect: hide the helper");
    }
    private static void Login() => Expect.True(1 > 2);
}

public static class Step4
{
    public static void Run()
    {
        var ana = new Customer("Ana", 30, new Address("Almaty", "050000"), null);
        Check.Sequence([], Differences.Between(ana, ana with { }), "the differences between equal customers", "Between");
        Check.Sequence(["Age: expected 30, was 31", "Address.City: expected Almaty, was Astana"], Differences.Between(ana, ana with { Age = 31, Address = new("Astana", "050000") }), "two differences", "Between");
        Check.Sequence(["Address.Country.Code: expected KZ, was DE"], Differences.Between(ana with { Address = new("A", "1", new("KZ")) }, ana with { Address = new("A", "1", new("DE")) }), "the whole path of a deep difference", "Between: path");
        string[] gone;
        try { gone = Differences.Between(ana, ana with { Address = null }).ToArray(); }
        catch (Exception error) when (error is not NotImplementedException) { Check.Fail("a difference when one side is null", error.GetType().Name, "Between: look for null first"); return; }
        Check.That(gone is [var only] && only.StartsWith("Address: expected") && only.EndsWith("was null"), "one difference: Address ... was null", Check.Show(gone), "Between");
    }
}

public static class Step5
{
    public static void Run()
    {
        Check.That(Catch.Failure(() => { using var all = new Soft(); all.Check(() => { }); }) is null, "no exception when nothing has failed", "an exception", "Soft.Dispose");
        var reached = false;
        var error = Catch.Failure(() =>
        {
            using var all = new Soft();
            all.Check(() => throw new AssertionException("wrong total"));
            all.Check(() => throw new AssertionException("wrong currency"));
            reached = true;
        });
        Check.That(reached, "the code after a failed check still runs", "it does not", "Soft.Check");
        Check.Equal("2 checks failed\n1. wrong total\n2. wrong currency", error?.Message.ReplaceLineEndings("\n").Trim() ?? "no failure", "a message with both failures", "Soft.Dispose");
        Check.Throws<IOException>(() => { using var all = new Soft(); all.Check(() => throw new IOException()); }, "an exception that is no assertion", "Soft.Check: only failed checks are collected");
    }
}

public static class Step6
{
    public static async Task Run()
    {
        var time = new FakeTimeProvider { AutoAdvanceAmount = TimeSpan.FromMilliseconds(1) };
        async Task Pump(Task work) { for (var i = 0; i < 2000 && !work.IsCompleted; i++) { time.Advance(TimeSpan.FromMilliseconds(100)); await Task.Delay(1); } Check.That(work.IsCompleted, "an end after the limit", "it still waits", "Eventually: the limit"); await work; }
        var asked = 0;
        await Pump(Eventually.Passes(() => { if (++asked < 3) throw new AssertionException("not yet"); }, TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(100), time));
        Check.Equal(3, asked, "the number of attempts until it passes", "Eventually");
        var error = await Check.ThrowsAsync<AssertionException>(() => Pump(Eventually.Passes(() => throw new AssertionException("state is open"), TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(100), time)), "a check that never passes", "Eventually");
        Check.That(error.Message.Contains("state is open") && error.Message.Contains("attempts"), "a message with the last failure and the number of attempts", error.Message, "Eventually");
        var fault = 0;
        try { await Pump(Eventually.Passes(() => { fault++; throw new NullReferenceException(); }, TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(100), time)); } catch (Exception other) when (other is not CheckFailedException) { }
        Check.Equal(1, fault, "the number of attempts for a fault in the test, such as a NullReferenceException", "Eventually: waiting does not repair it");
    }
}

public static class Step7
{
    private static void Same(string expected, string actual, string what, params string[] differences) =>
        Check.Sequence(differences, JsonMatch.Differences(expected, actual), what, "Differences");
    public static void Run()
    {
        Same("""{"id":7}""", """{"id":7,"created":"today"}""", "more fields than you asked for");
        Same("""{"price":4.50}""", """{"price":4.5}""", "the amounts 4.50 and 4.5");
        Same("""{"id":7,"state":"paid"}""", """{"id":8}""", "a wrong and a missing field", "$.id: expected 7, was 8", "$.state: missing");
        Same("""{"order":{"lines":[{"sku":"tea"},{"sku":"cup"}]}}""", """{"order":{"lines":[{"sku":"tea"},{"sku":"pot"}]}}""", "a difference deep inside", "$.order.lines[1].sku: expected \"cup\", was \"pot\"");
        Same("""{"lines":[1]}""", """{"lines":[1,2]}""", "another number of elements", "$.lines: expected 1 elements, was 2");
        Same("""{"id":"7"}""", """{"id":7}""", "a text instead of a number", "$.id: expected \"7\", was 7");
        Same("""{"id":"<any>","key":"<any>"}""", """{"id":"f3a9"}""", "<any> needs a value, whatever it is", "$.key: missing");
        Same("""{"id":"<any>"}""", """{"id":null}""", "<any> with null", "$.id: expected any value, was null");
        Same("""{"note":null}""", """{"note":null}""", "null on both sides");
    }
}
