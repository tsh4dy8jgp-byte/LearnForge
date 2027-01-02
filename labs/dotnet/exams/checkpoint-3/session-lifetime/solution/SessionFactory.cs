using Microsoft.Extensions.DependencyInjection;

public interface IApiClient
{
    string Source { get; }
}

public sealed class LiveApiClient : IApiClient
{
    public string Source => "live";
}

public sealed class FakeApiClient : IApiClient
{
    public string Source => "fake";
}

public sealed class TestSession : IAsyncDisposable
{
    public Guid Id { get; } = Guid.NewGuid();
    public bool Disposed { get; private set; }
    public static int DisposedCount { get; set; }

    public ValueTask DisposeAsync()
    {
        if (!Disposed)
        {
            Disposed = true;
            DisposedCount++;
        }
        return ValueTask.CompletedTask;
    }
}

public sealed class OrderDriver(TestSession session, IApiClient client)
{
    public TestSession Session => session;
    public IApiClient Client => client;
}

public static class SessionFactory
{
    public static ServiceProvider Build(bool useFake)
    {
        var services = new ServiceCollection();
        services.AddScoped<TestSession>();

        // lab:begin Step 1: fix the captive dependency so ValidateScopes and ValidateOnBuild pass.
        // lab:give services.AddSingleton<OrderDriver>();
        services.AddScoped<OrderDriver>();
        // lab:end

        // lab:begin Step 2: swap in FakeApiClient when useFake is true.
        // lab:give services.AddScoped<IApiClient, LiveApiClient>();
        if (useFake)
            services.AddScoped<IApiClient, FakeApiClient>();
        else
            services.AddScoped<IApiClient, LiveApiClient>();
        // lab:end

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });
    }
}

public static class SessionRunner
{
    public static async Task<TestSession> RunAsync(ServiceProvider provider, Func<OrderDriver, Task> action)
    {
        // lab:begin Step 4: dispose the AsyncServiceScope deterministically even when action throws.
        // lab:give var scope = provider.CreateAsyncScope();
        await using var scope = provider.CreateAsyncScope();
        // lab:end
        var driver = scope.ServiceProvider.GetRequiredService<OrderDriver>();
        await action(driver);
        return driver.Session;
    }
}
