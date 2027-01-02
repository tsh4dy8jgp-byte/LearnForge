using Labs.Checks;
using Microsoft.Extensions.DependencyInjection;

namespace Tests.Sample
{
    public sealed class CleanOrderTest(OrdersService orders)
    {
        public Task<string> Run() => orders.LookupAsync("1");
    }

    public sealed class LeakyDriverTest
    {
        private readonly Drivers.LegacyDriver _driver;
        public LeakyDriverTest(Drivers.LegacyDriver driver) => _driver = driver;
        public string? LastUrl => _driver.LastUrl;
    }

    public sealed class GenericLeakTest
    {
        public Task<Drivers.LegacyDriver>? Pending { get; set; }
    }
}

public sealed class CaptiveLoginSteps(IBrowserSession session)
{
    public Guid SessionId => session.SessionId;
}

public sealed class FakeOrdersClient(string prefix) : IOrdersApiClient
{
    public Task<string> GetStatusAsync(string orderId) => Task.FromResult($"{prefix}:{orderId}");
}

public sealed class PushChannelAdapter : IChannelAdapter
{
    public string Channel => "push";
    public string Send(string message) => $"push:{message}";
}

public sealed class TrackingAsyncDisposable : IAsyncDisposable
{
    public bool Disposed { get; private set; }
    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}

public static class Step1
{
    public static async Task Run()
    {
        Drivers.LegacyDriver.ResetCounters();
        var config = new FrameworkConfig("https://shop.local", 5000);
        var factory = new BrowserSessionFactory();
        await using var s1 = factory.Create(config);
        await using var s2 = factory.Create(config);
        Check.That(s1.SessionId != s2.SessionId, "two distinct session IDs", "same SessionId returned", "BrowserSessionFactory.Create");
        await s1.OpenAsync("/cart");
        Check.Sequence(["https://shop.local/cart"], s1.VisitedUrls, "visited URLs on first session", "BrowserSession.OpenAsync");
        Check.Equal(2, Drivers.LegacyDriver.CreatedCount, "driver instances created", "BrowserSessionFactory.Create");
        await s1.DisposeAsync();
        Check.That(s1.IsDisposed && !s2.IsDisposed, "disposing s1 closes only s1", $"s1={s1.IsDisposed}, s2={s2.IsDisposed}", "BrowserSessionFactory.Create");
    }
}

public static class Step2
{
    public static async Task Run()
    {
        var services = new ServiceCollection();
        var config = new FrameworkConfig("https://shop.local", 3000);
        FrameworkContainer.RegisterCore(services, config);
        await using var provider = services.BuildServiceProvider();

        Check.That(ReferenceEquals(config, provider.GetRequiredService<FrameworkConfig>()), "singleton FrameworkConfig", "different instance", "FrameworkContainer.RegisterCore");

        await using var scopeA = provider.CreateAsyncScope();
        await using var scopeB = provider.CreateAsyncScope();

        var sessionA1 = scopeA.ServiceProvider.GetRequiredService<IBrowserSession>();
        var sessionA2 = scopeA.ServiceProvider.GetRequiredService<IBrowserSession>();
        var sessionB1 = scopeB.ServiceProvider.GetRequiredService<IBrowserSession>();
        Check.That(sessionA1.SessionId == sessionA2.SessionId, "same scoped IBrowserSession within one scope", "different session IDs in the same scope", "FrameworkContainer.RegisterCore: AddScoped");
        Check.That(sessionA1.SessionId != sessionB1.SessionId, "distinct scoped IBrowserSession across scopes", "same session ID across scopes", "FrameworkContainer.RegisterCore: AddScoped");

        var flow1 = scopeA.ServiceProvider.GetRequiredService<OrderFlowHelper>();
        var flow2 = scopeA.ServiceProvider.GetRequiredService<OrderFlowHelper>();
        Check.That(flow1.InstanceId != flow2.InstanceId, "transient OrderFlowHelper returns new instance each time", "same OrderFlowHelper instance reused", "FrameworkContainer.RegisterCore: AddTransient");
        Check.Equal(sessionA1.SessionId, flow1.SessionId, "flow helper shares current scope session", "OrderFlowHelper");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var valid = new ServiceCollection();
        FrameworkContainer.RegisterCore(valid, new FrameworkConfig("https://shop.local", 3000));
        await using (var provider = FrameworkContainer.BuildStrictProvider(valid))
        {
            Check.Throws<InvalidOperationException>(() => provider.GetRequiredService<IBrowserSession>(), "resolving scoped service from root fails when ValidateScopes is on", "FrameworkContainer.BuildStrictProvider: ValidateScopes");
        }

        var captive = new ServiceCollection();
        FrameworkContainer.RegisterCore(captive, new FrameworkConfig("https://shop.local", 3000));
        captive.AddSingleton<CaptiveLoginSteps>();
        Check.Throws<AggregateException>(() => FrameworkContainer.BuildStrictProvider(captive), "captive scoped dependency in singleton fails on build", "FrameworkContainer.BuildStrictProvider: ValidateOnBuild + ValidateScopes");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        var services = new ServiceCollection();
        FrameworkContainer.RegisterCore(services, new FrameworkConfig("https://shop.local", 3000));
        var fake = new FakeOrdersClient("fake");
        FrameworkContainer.OverrideOrdersClient(services, fake);
        var count = services.Count(d => d.ServiceType == typeof(IOrdersApiClient));
        Check.Equal(1, count, "exactly one IOrdersApiClient descriptor after override", "FrameworkContainer.OverrideOrdersClient: remove previous descriptors");
        using var provider = FrameworkContainer.BuildStrictProvider(services);
        var orders = provider.GetRequiredService<OrdersService>();
        Check.Equal("fake:ORD-42", await orders.LookupAsync("ORD-42"), "OrdersService uses the fake client", "FrameworkContainer.OverrideOrdersClient");
    }
}

public static class Step5
{
    public static void Run()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IChannelAdapter, EmailChannelAdapter>();
        services.AddSingleton<IChannelAdapter, SmsChannelAdapter>();
        services.AddSingleton<IChannelAdapter, PushChannelAdapter>();
        services.AddTransient<ChannelRouter>();
        using var provider = services.BuildServiceProvider();
        var router = provider.GetRequiredService<ChannelRouter>();
        Check.Equal("email:hi", router.Dispatch("email", "hi"), "email adapter dispatch", "ChannelRouter.Dispatch");
        Check.Equal("sms:hi", router.Dispatch("SMS", "hi"), "case-insensitive sms adapter dispatch", "ChannelRouter.Dispatch");
        Check.Equal("push:hi", router.Dispatch("push", "hi"), "open/closed push adapter dispatch", "ChannelRouter.Dispatch");
        Check.Throws<KeyNotFoundException>(() => router.Dispatch("fax", "hi"), "unknown channel throws KeyNotFoundException", "ChannelRouter.Dispatch");
    }
}

public static class Step6
{
    public static void Run()
    {
        var clean = ArchitectureRules.FindDriverViolations([typeof(Tests.Sample.CleanOrderTest), typeof(Drivers.LegacyDriver)]);
        Check.Sequence([], clean, "clean test has zero violations", "ArchitectureRules.FindDriverViolations");

        var violations = ArchitectureRules.FindDriverViolations([
            typeof(Tests.Sample.CleanOrderTest),
            typeof(Tests.Sample.LeakyDriverTest),
            typeof(Tests.Sample.GenericLeakTest),
        ]);
        Check.That(violations.Any(v => v.Contains("LeakyDriverTest") && v.Contains("LegacyDriver")), "flags direct field/ctor dependency on Drivers.*", Check.Show(violations), "ArchitectureRules.FindDriverViolations");
        Check.That(violations.Any(v => v.Contains("GenericLeakTest") && v.Contains("LegacyDriver")), "flags generic Task<Drivers.*> dependency", Check.Show(violations), "ArchitectureRules.FindDriverViolations: unwrap generic args");
    }
}

public static class Step7
{
    public static async Task Run()
    {
        var services = new ServiceCollection();
        TrackingAsyncDisposable? created = null;
        services.AddScoped<TrackingAsyncDisposable>(_ => created = new TrackingAsyncDisposable());
        using var root = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        await TestScopeRunner.RunInScopeAsync(root, sp =>
        {
            var item = sp.GetRequiredService<TrackingAsyncDisposable>();
            Check.That(!item.Disposed, "not disposed while running", "already disposed", "TestScopeRunner.RunInScopeAsync");
            return Task.CompletedTask;
        });
        Check.That(created is { Disposed: true }, "scope disposed after passing test", "not disposed", "TestScopeRunner.RunInScopeAsync");

        created = null;
        var error = await Check.ThrowsAsync<InvalidOperationException>(
            () => TestScopeRunner.RunInScopeAsync(root, sp =>
            {
                _ = sp.GetRequiredService<TrackingAsyncDisposable>();
                throw new InvalidOperationException("boom");
            }),
            "test exception propagates",
            "TestScopeRunner.RunInScopeAsync");
        Check.Equal("boom", error.Message, "original exception message preserved", "TestScopeRunner.RunInScopeAsync");
        Check.That(created is { Disposed: true }, "scope disposed even after test throws", "not disposed on exception", "TestScopeRunner.RunInScopeAsync: await using");
    }
}

public static class Step8
{
    public static async Task Run()
    {
        Drivers.LegacyDriver.ResetCounters();
        var config = new FrameworkConfig("https://orders.local", 4000);
        var fake = new FakeOrdersClient("stub");
        await using var suite = RefactoredSuite.Create(config, fake, new PushChannelAdapter());

        // 1. Strict scope validation enforced
        Check.Throws<InvalidOperationException>(() => suite.Provider.GetRequiredService<IBrowserSession>(), "root scoped resolution rejected", "RefactoredSuite.Create: strict provider");
        // 2. Singleton config preserved
        Check.That(ReferenceEquals(config, suite.Provider.GetRequiredService<FrameworkConfig>()), "singleton config preserved", "different config", "RefactoredSuite.Create");
        // 3. Single orders client descriptor after override
        var report1 = await suite.RunCheckoutAsync("101", "email");
        var report2 = await suite.RunCheckoutAsync("102", "push");
        // 4-5. Fake orders override active
        Check.Equal("stub:101", report1.OrderStatus, "first order status from fake", "RefactoredSuite.Create");
        Check.Equal("stub:102", report2.OrderStatus, "second order status from fake", "RefactoredSuite.Create");
        // 6-7. Default + extra channels dispatched without switch
        Check.Equal("email:101:stub:101", report1.ChannelResult, "default email channel works", "RefactoredSuite.RunCheckoutAsync");
        Check.Equal("push:102:stub:102", report2.ChannelResult, "extra push channel works", "RefactoredSuite.RunCheckoutAsync");
        // 8. Scoped session per run
        Check.That(report1.SessionId != report2.SessionId, "each test run gets a fresh session", "session leaked across runs", "RefactoredSuite.RunCheckoutAsync");
        // 9. URLs recorded properly
        Check.Sequence(["https://orders.local/orders/101"], report1.VisitedUrls, "first run visited URL", "CheckoutFlow");
        Check.Sequence(["https://orders.local/orders/102"], report2.VisitedUrls, "second run visited URL", "CheckoutFlow");
        // 10. Drivers deterministically created and disposed
        Check.Equal(2, Drivers.LegacyDriver.CreatedCount, "two drivers created for two runs", "RefactoredSuite.RunCheckoutAsync");
        Check.Equal(2, Drivers.LegacyDriver.DisposedCount, "both drivers disposed after runs", "RefactoredSuite.RunCheckoutAsync");
        // 11. Zero architecture violations in Tests.Refactored
        var arch = ArchitectureRules.FindDriverViolations([typeof(Tests.Refactored.CheckoutFlow), typeof(Tests.Refactored.SuiteRunReport)]);
        Check.Sequence([], arch, "Tests.Refactored has zero Drivers.* dependencies", "RefactoredSuite");
        // 12. Real default suite works without override
        await using var realSuite = RefactoredSuite.Create(config);
        var realReport = await realSuite.RunCheckoutAsync("77", "sms");
        Check.Equal("real:77", realReport.OrderStatus, "default real client active when no override", "RefactoredSuite.Create");
    }
}
