using Microsoft.Extensions.DependencyInjection;

namespace Drivers
{
    public interface ILowLevelDriver : IAsyncDisposable
    {
        bool IsOpen { get; }
        bool IsDisposed { get; }
        string? LastUrl { get; }
        Task NavigateAsync(string url);
    }

    public sealed class LegacyDriver : ILowLevelDriver
    {
        public bool IsOpen { get; private set; }
        public bool IsDisposed { get; private set; }
        public string? LastUrl { get; private set; }
        public static int CreatedCount { get; private set; }
        public static int DisposedCount { get; private set; }

        public LegacyDriver()
        {
            CreatedCount++;
            IsOpen = true;
        }

        public static void ResetCounters()
        {
            CreatedCount = 0;
            DisposedCount = 0;
        }

        public Task NavigateAsync(string url)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            LastUrl = url;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            if (!IsDisposed)
            {
                IsDisposed = true;
                IsOpen = false;
                DisposedCount++;
            }
            return ValueTask.CompletedTask;
        }
    }
}

public sealed record FrameworkConfig(string BaseUrl, int TimeoutMs);

public interface IBrowserSession : IAsyncDisposable
{
    Guid SessionId { get; }
    bool IsDisposed { get; }
    IReadOnlyList<string> VisitedUrls { get; }
    Task OpenAsync(string relativePath);
}

public interface IBrowserSessionFactory
{
    IBrowserSession Create(FrameworkConfig config);
}

public sealed class BrowserSession(FrameworkConfig config, Drivers.ILowLevelDriver driver) : IBrowserSession
{
    private readonly List<string> _visited = [];

    public Guid SessionId { get; } = Guid.NewGuid();
    public bool IsDisposed => driver.IsDisposed;
    public IReadOnlyList<string> VisitedUrls => _visited;

    public async Task OpenAsync(string relativePath)
    {
        var full = $"{config.BaseUrl.TrimEnd('/')}/{relativePath.TrimStart('/')}";
        await driver.NavigateAsync(full);
        _visited.Add(full);
    }

    public ValueTask DisposeAsync() => driver.DisposeAsync();
}

public sealed class BrowserSessionFactory : IBrowserSessionFactory
{
    public IBrowserSession Create(FrameworkConfig config)
    {
        // lab:begin Step 1: create a fresh driver and wrap it in a BrowserSession.
        Drivers.ILowLevelDriver driver = new Drivers.LegacyDriver();
        return new BrowserSession(config, driver);
        // lab:end
    }
}

public interface IOrdersApiClient
{
    Task<string> GetStatusAsync(string orderId);
}

public sealed class RealOrdersApiClient : IOrdersApiClient
{
    public Task<string> GetStatusAsync(string orderId) => Task.FromResult($"real:{orderId}");
}

public sealed class OrdersService(IOrdersApiClient client)
{
    public Task<string> LookupAsync(string orderId) => client.GetStatusAsync(orderId);
}

public sealed class OrderFlowHelper(IBrowserSession session, FrameworkConfig config)
{
    public Guid InstanceId { get; } = Guid.NewGuid();
    public Guid SessionId => session.SessionId;
    public string BaseUrl => config.BaseUrl;
}

public interface IChannelAdapter
{
    string Channel { get; }
    string Send(string message);
}

public sealed class EmailChannelAdapter : IChannelAdapter
{
    public string Channel => "email";
    public string Send(string message) => $"email:{message}";
}

public sealed class SmsChannelAdapter : IChannelAdapter
{
    public string Channel => "sms";
    public string Send(string message) => $"sms:{message}";
}

public sealed class ChannelRouter(IEnumerable<IChannelAdapter> adapters)
{
    public string Dispatch(string channel, string message)
    {
        // lab:begin Step 5: resolve the matching IChannelAdapter without a switch statement.
        var adapter = adapters.FirstOrDefault(a => string.Equals(a.Channel, channel, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"No channel adapter registered for '{channel}'.");
        return adapter.Send(message);
        // lab:end
    }
}

public static class FrameworkContainer
{
    public static IServiceCollection RegisterCore(IServiceCollection services, FrameworkConfig config)
    {
        // lab:begin Step 2: register config and factory as singleton, session as scoped, flow helper as transient.
        services.AddSingleton(config);
        services.AddSingleton<IBrowserSessionFactory, BrowserSessionFactory>();
        services.AddScoped<IBrowserSession>(sp => sp.GetRequiredService<IBrowserSessionFactory>().Create(sp.GetRequiredService<FrameworkConfig>()));
        services.AddTransient<OrderFlowHelper>();
        services.AddSingleton<IOrdersApiClient, RealOrdersApiClient>();
        services.AddTransient<OrdersService>();
        return services;
        // lab:end
    }

    public static ServiceProvider BuildStrictProvider(IServiceCollection services)
    {
        // lab:begin Step 3: enable both ValidateScopes and ValidateOnBuild.
        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        });
        // lab:end
    }

    public static IServiceCollection OverrideOrdersClient(IServiceCollection services, IOrdersApiClient fake)
    {
        // lab:begin Step 4: replace every existing IOrdersApiClient registration with the fake singleton.
        var existing = services.Where(d => d.ServiceType == typeof(IOrdersApiClient)).ToList();
        foreach (var descriptor in existing)
            services.Remove(descriptor);
        services.AddSingleton<IOrdersApiClient>(fake);
        return services;
        // lab:end
    }
}

public static class ArchitectureRules
{
    public static IReadOnlyList<string> FindDriverViolations(IEnumerable<Type> types)
    {
        // lab:begin Step 6: report any type in Tests.* whose members reference any type in Drivers.*.
        var violations = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var type in types)
        {
            if (!IsInNamespace(type, "Tests")) continue;
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.DeclaredOnly;

            foreach (var field in type.GetFields(flags))
                CheckType(type, field.FieldType, violations);
            foreach (var prop in type.GetProperties(flags))
                CheckType(type, prop.PropertyType, violations);
            foreach (var ctor in type.GetConstructors(flags))
                foreach (var p in ctor.GetParameters())
                    CheckType(type, p.ParameterType, violations);
            foreach (var method in type.GetMethods(flags))
            {
                CheckType(type, method.ReturnType, violations);
                foreach (var p in method.GetParameters())
                    CheckType(type, p.ParameterType, violations);
            }
        }
        return violations.ToArray();

        static bool IsInNamespace(Type t, string root) =>
            t.Namespace is { } ns && (ns == root || ns.StartsWith(root + ".", StringComparison.Ordinal));

        static void CheckType(Type owner, Type candidate, SortedSet<string> violations)
        {
            if (candidate.IsArray && candidate.GetElementType() is { } elem)
            {
                CheckType(owner, elem, violations);
                return;
            }
            if (candidate.IsGenericType)
            {
                foreach (var arg in candidate.GetGenericArguments())
                    CheckType(owner, arg, violations);
            }
            if (IsInNamespace(candidate, "Drivers"))
                violations.Add($"{owner.FullName} -> {candidate.FullName}");
        }
        // lab:end
    }
}

public static class TestScopeRunner
{
    public static async Task RunInScopeAsync(IServiceProvider root, Func<IServiceProvider, Task> test)
    {
        // lab:begin Step 7: run the test inside an AsyncServiceScope that always disposes even when test throws.
        await using var scope = root.CreateAsyncScope();
        await test(scope.ServiceProvider);
        // lab:end
    }
}
