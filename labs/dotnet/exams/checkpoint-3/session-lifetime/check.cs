using Labs.Checks;
using Microsoft.Extensions.DependencyInjection;
using Check = Labs.Checks.Check;

public sealed class HttpTransport;
public sealed class RawStore;
public sealed class GoodOrderTests(OrderDriver driver)
{
    public OrderDriver Driver => driver;
}
public sealed class BadTransportTests(HttpTransport transport)
{
    public HttpTransport Transport => transport;
}
public sealed class BadStoreTests
{
    private readonly RawStore? store = null;
    public RawStore? Store => store;
}

public static class Step1
{
    public static async Task Run()
    {
        ServiceProvider provider;
        try
        {
            provider = SessionFactory.Build(useFake: true);
        }
        catch (Exception ex)
        {
            Check.Fail("BuildServiceProvider with ValidateScopes succeeds", ex.Message, "SessionFactory.Build");
            return;
        }

        await using (provider)
        {
            await using var scopeA = provider.CreateAsyncScope();
            await using var scopeB = provider.CreateAsyncScope();
            var dA = scopeA.ServiceProvider.GetRequiredService<OrderDriver>();
            var dB = scopeB.ServiceProvider.GetRequiredService<OrderDriver>();
            Check.That(dA.Session.Id != dB.Session.Id, "each scope gets its own TestSession", "same session reused across scopes", "SessionFactory.Build");
        }
    }
}

public static class Step2
{
    public static async Task Run()
    {
        await using var fakeProvider = SessionFactory.Build(useFake: true);
        await using var fakeScope = fakeProvider.CreateAsyncScope();
        var fake = fakeScope.ServiceProvider.GetRequiredService<IApiClient>();
        Check.That(fake is FakeApiClient && fake.Source == "fake", "FakeApiClient resolved when useFake is true", fake.GetType().Name, "SessionFactory.Build");

        await using var liveProvider = SessionFactory.Build(useFake: false);
        await using var liveScope = liveProvider.CreateAsyncScope();
        var live = liveScope.ServiceProvider.GetRequiredService<IApiClient>();
        Check.That(live is LiveApiClient && live.Source == "live", "LiveApiClient resolved when useFake is false", live.GetType().Name, "SessionFactory.Build");
    }
}

public static class Step3
{
    public static void Run()
    {
        var violations = ArchitectureCheck.Violations(typeof(BadTransportTests).Assembly);
        Check.Sequence(
            ["BadStoreTests->RawStore", "BadTransportTests->HttpTransport"],
            violations,
            "reflection architecture violations",
            "ArchitectureCheck.Violations");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        TestSession.DisposedCount = 0;
        using var provider = SessionFactory.Build(useFake: true);
        TestSession? captured = null;

        await Check.ThrowsAsync<InvalidOperationException>(
            () => SessionRunner.RunAsync(provider, driver =>
            {
                captured = driver.Session;
                throw new InvalidOperationException("boom");
            }),
            "exception bubbles out of RunAsync",
            "SessionRunner.RunAsync");

        Check.That(captured is { Disposed: true } && TestSession.DisposedCount == 1,
            "scoped TestSession disposed deterministically on throw",
            $"Disposed={captured?.Disposed}, DisposedCount={TestSession.DisposedCount}",
            "SessionRunner.RunAsync");
    }
}
