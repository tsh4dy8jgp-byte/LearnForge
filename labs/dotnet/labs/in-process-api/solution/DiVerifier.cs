using Microsoft.Extensions.DependencyInjection;

public static class DiVerifier
{
    /// <summary>
    /// Returns true when the registered services contain a captive scoped dependency inside a singleton.
    /// Uses ServiceProviderOptions with ValidateScopes = true and ValidateOnBuild = true.
    /// </summary>
    public static bool HasCaptiveDependency(Action<IServiceCollection> register)
    {
        // lab:begin Challenge: build the service provider with ValidateScopes and ValidateOnBuild enabled.
        var services = new ServiceCollection();
        register(services);
        try
        {
            using var provider = services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true,
            });
            return false;
        }
        catch (Exception error) when (error is AggregateException or InvalidOperationException)
        {
            return error.ToString().Contains("scoped", StringComparison.OrdinalIgnoreCase);
        }
        // lab:end
    }
}
