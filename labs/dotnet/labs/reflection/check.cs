using Labs.Checks;

public class BasePage { private readonly string url = "http://base"; protected int visits = 2; public string Url => url; [Spec] public void Opens() { } }
public class LoginPage : BasePage { private readonly string user = "ana"; public string User => user; [Spec] public void Accepts() { } [Spec] private void Hidden() { } public void Helper() { } [Spec] public static void Shared() { } }
public abstract class AbstractPage { [Spec] public void Opens() { } }
public class GenericPage<T> { [Spec] public void Opens() { } }
public class NeedsArgument(string url) { public string Url => url; [Spec] public void Opens() { } }
public class NoSpecs { public void Opens() { } }

public static class Step1
{
    public static void Run()
    {
        Check.Sequence(["Accepts", "Opens"], Discovery.Specs(typeof(LoginPage)), "the specs of LoginPage, which has an inherited, a private and a static one", "Specs: public methods of an object");
        Check.Sequence([], Discovery.Specs(typeof(NoSpecs)), "the specs of a class without any", "Specs: the attribute");
    }
}

public static class Step2
{
    public static void Run()
    {
        var found = Discovery.Classes(typeof(LoginPage).Assembly).Select(t => t.Name).Where(n => n is "BasePage" or "LoginPage" or "AbstractPage" or "GenericPage`1" or "NeedsArgument" or "NoSpecs");
        Check.Sequence(["BasePage", "LoginPage"], found, "the classes that a runner can create and run", "Classes: abstract, generic, constructor with an argument, or no spec");
    }
}

public class Throws { public void Break() => throw new InvalidDataException("bad row"); }

public static class Step3
{
    public static void Run()
    {
        try { Discovery.Invoke(typeof(Throws), nameof(Throws.Break)); }
        catch (System.Reflection.TargetInvocationException) { Check.Fail("the original InvalidDataException", "a TargetInvocationException with the original one inside", "Invoke: BindingFlags.DoNotWrapExceptions"); }
        catch (InvalidDataException error)
        {
            Check.That(error.StackTrace!.Contains("Break"), "a stack trace that still shows the method Break", error.StackTrace, "Invoke: do not throw the inner exception again");
            return;
        }
        Check.Fail("the exception of the method reaches the caller", "nothing was thrown", "Invoke");
    }
}

public class Resource : IDisposable
{
    public static int Open;
    public Resource() => Open++;
    public void Use() { }
    public void Fail() => throw new TimeoutException();
    public void Dispose() => Open--;
}

public static class Step4
{
    public static void Run()
    {
        Discovery.Invoke(typeof(Resource), "Use");
        Check.Equal(0, Resource.Open, "the objects that are still open after a method that works", "Invoke: dispose the object");
        try { Discovery.Invoke(typeof(Resource), "Fail"); } catch (TimeoutException) { }
        Check.Equal(0, Resource.Open, "the objects that are still open after a method that throws", "Invoke: dispose in finally");
    }
}

public static class Step5
{
    public static void Run()
    {
        var page = new LoginPage();
        Check.Equal("ana", Discovery.Private<string>(page, "user"), "the field user of LoginPage", "Private: BindingFlags.NonPublic and Instance");
        Check.Equal("http://base", Discovery.Private<string>(page, "url"), "the private field url that the base class declares", "Private: go through the base types");
        var error = Check.Throws<MissingFieldException>(() => Discovery.Private<string>(page, "pasword"), "reading a field that does not exist", "Private");
        Check.That(error.Message.Contains("pasword"), "a message that names the field", error.Message, "Private");
    }
}

public enum Browser { Chrome, Firefox }
public class Row { public string Name { get; set; } = ""; public int Count { get; set; } public double Price { get; set; } public bool Active { get; set; } public Browser Browser { get; set; } public int? Limit { get; set; } = 5; public Browser? Other { get; set; } public string Id { get; } = "fixed"; }

public static class Step6
{
    public static void Run()
    {
        var before = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new("de-DE");
        try
        {
            var row = new Row();
            Discovery.Fill(row, new Dictionary<string, string> { ["Name"] = "tea", ["Count"] = "3" });
            Check.Equal(("tea", 3), (row.Name, row.Count), "a text and a number", "Fill: Convert.ChangeType");
            Discovery.Fill(row, new Dictionary<string, string> { ["Price"] = "12.5", ["Active"] = "true" });
            Check.Equal((12.5, true), (row.Price, row.Active), "the price 12.5 on a German computer, and a bool", "Fill: CultureInfo.InvariantCulture");
            Discovery.Fill(row, new Dictionary<string, string> { ["Browser"] = "Firefox" });
            Check.Equal(Browser.Firefox, row.Browser, "an enum", "Fill: Convert.ChangeType cannot convert to an enum");
            Discovery.Fill(row, new Dictionary<string, string> { ["Limit"] = "", ["Other"] = "Firefox" });
            Check.Equal(((int?)null, (Browser?)Browser.Firefox), (row.Limit, row.Other), "nullable properties, one of them from an empty text", "Fill: Nullable.GetUnderlyingType");
            foreach (var name in new[] { "Nmae", "Id" })
            {
                var error = Check.Throws<ArgumentException>(() => Discovery.Fill(row, new Dictionary<string, string> { [name] = "x" }), $"the name {name}, which cannot be set", "Fill");
                Check.That(error.Message.Contains(name), $"a message that contains {name}", error.Message, "Fill");
            }
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = before; }
    }
}

public static class Step7
{
    public static void Run()
    {
        var getter = Discovery.Getter<Row, int>("Count");
        Check.Equal(4, getter(new Row { Count = 4 }), "the value that the delegate reads", "Getter");
        Check.That(getter.Method == typeof(Row).GetProperty("Count")!.GetMethod, "a delegate that points to the get method itself", $"one that points to {getter.Method.Name}", "Getter: MethodInfo.CreateDelegate, without reflection in each call");
    }
}

public class Log { public static readonly List<string> Lines = []; }
public class SuiteBase : IDisposable { [Before] public void BaseFirst() => Log.Lines.Add("base"); public void Dispose() => Log.Lines.Add("dispose"); }
public class Suite : SuiteBase
{
    private int calls;
    [Before] protected void Own() => Log.Lines.Add("own");
    [Spec] public void A() { calls++; Log.Lines.Add("A" + calls); }
    [Spec] public void B() { calls++; Log.Lines.Add("B" + calls); throw new InvalidOperationException("no stock"); }
    [Spec] public async Task C() { await Task.Delay(50); throw new TimeoutException("late"); }
    [Spec] private void D() { }
    [Spec] public void E(int x) { }
}
public class BadBefore : IDisposable { [Before] public void Broken() => throw new IOException("no database"); [Spec] public void Never() => Log.Lines.Add("never"); public void Dispose() => throw new Exception("second"); }
public class BadConstructor { public BadConstructor() => throw new NotSupportedException("no browser"); [Spec] public void X() { } }
public class BadDispose : IDisposable { [Spec] public void Fine() { } public void Dispose() => throw new IOException("cannot close"); }

public static class Step8
{
    public static async Task Run()
    {
        var results = await MiniRunner.Run(typeof(Suite));
        Check.Sequence(["A", "B", "C", "D", "E"], results.Select(r => r.Method), "the methods in the results", "Run: each method with [Spec], also those that cannot run");
        Check.Sequence(["base", "own", "A1", "dispose", "base", "own", "B1", "dispose"], Log.Lines.Take(8), "what ran for A and B", "Run: a new object for each spec, the base class first, and Dispose also after a failure");
        Check.Equal(new SpecResult("Suite", "A", Verdict.Passed), results[0], "the result of A", "Run");
        Check.Equal(new SpecResult("Suite", "B", Verdict.Failed, "no stock"), results[1], "the result of B", "Run: the message of the original exception");
        Check.Equal(new SpecResult("Suite", "C", Verdict.Failed, "late"), results[2], "the result of C, which fails after 50 ms", "Run: await the task");
        Check.Equal((Verdict.Invalid, "must be public"), (results[3].Verdict, results[3].Message), "the private method D", "Run: a silent skip would hide a mistake");
        Check.Equal((Verdict.Invalid, "must not have parameters"), (results[4].Verdict, results[4].Message), "the method E with a parameter", "Run");
        Log.Lines.Clear();
        var bad = await MiniRunner.Run(typeof(BadBefore), typeof(BadConstructor), typeof(BadDispose));
        Check.Sequence(["no database", "no browser", "cannot close"], bad.Select(r => r.Message), "the messages when Before, the constructor or Dispose throws", "Run: Dispose never hides an earlier message");
        Check.That(bad.All(r => r.Verdict == Verdict.Failed), "all three are Failed", string.Join(", ", bad.Select(r => r.Verdict)), "Run");
        Check.Equal(0, Log.Lines.Count, "the specs that ran after a failed Before", "Run: after a failed Before the spec does not run");
    }
}

[AttributeUsage(AttributeTargets.Method)] public sealed class NoteAttribute(string text) : Attribute { public string Text { get; } = text; }
public class Noted { [Note("slow")] public void Pays() { } public void Adds() { } [Note("new")] public void Counts() { } [Note("hidden")] internal void Hidden() { } }

public static class Step9
{
    public static void Run()
    {
        List<(string Method, NoteAttribute Mark)> marked = Memory.Marked<NoteAttribute>(typeof(Noted));
        Check.Sequence(["Counts", "Pays"], marked.Select(m => m.Method), "the public methods with [Note]", "Marked: only methods that carry the attribute");
        Check.Sequence(["new", "slow"], marked.Select(m => m.Mark.Text), "the texts of the attributes", "Marked");
        Check.That(typeof(Memory).GetMethod("Marked")!.GetGenericArguments()[0].GetGenericParameterConstraints() is [var limit] && limit == typeof(Attribute), "T limited to attributes", "T without this constraint", "Marked: where T : Attribute");
    }
}
