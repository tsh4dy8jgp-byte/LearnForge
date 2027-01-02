using NUnit.Framework;

/// <summary>Stands for a WebDriver or a Playwright browser.</summary>
public sealed class Browser
{
    public static int Opened, Open;
    private volatile bool closed;
    private string page = "";

    public Browser() { Interlocked.Increment(ref Opened); Interlocked.Increment(ref Open); }

    public void Visit(string url)
    {
        page = url;
        Thread.Sleep(60);
        if (closed) throw new ObjectDisposedException(nameof(Browser));
        if (page != url) throw new InvalidOperationException($"{url} was replaced with {page}");
    }

    public void Close() { closed = true; Interlocked.Decrement(ref Open); }
}

[Parallelizable(ParallelScope.All)]
// lab:begin Step 2: one browser for each test.
// lab:give public class ShopPages
// lab:give {
// lab:give     private static readonly Browser browser = new();
// lab:give
// lab:give     [TearDown] public void Stop() => browser.Close();
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class ShopPages
{
    private Browser browser = null!;

    [SetUp] public void Start() => browser = new Browser();
    [TearDown] public void Stop() => browser.Close();
    // lab:end

    [Test] public void Home() => browser.Visit("/");
    [Test] public void Basket() => browser.Visit("/basket");
    [Test] public void Login() => browser.Visit("/login");
    [Test] public void Help() => browser.Visit("/help");
}
