using Microsoft.Extensions.DependencyInjection;

namespace Tests.Refactored
{
    public sealed record SuiteRunReport(
        string OrderStatus,
        string ChannelResult,
        IReadOnlyList<string> VisitedUrls,
        Guid SessionId);

    public sealed class CheckoutFlow(
        IBrowserSession session,
        OrdersService orders,
        ChannelRouter router)
    {
        public async Task<SuiteRunReport> ExecuteAsync(string orderId, string channel)
        {
            await session.OpenAsync($"/orders/{orderId}");
            var status = await orders.LookupAsync(orderId);
            var notified = router.Dispatch(channel, $"{orderId}:{status}");
            return new SuiteRunReport(status, notified, session.VisitedUrls.ToArray(), session.SessionId);
        }
    }
}

public sealed class RefactoredSuite : IAsyncDisposable
{
    private readonly ServiceProvider _provider;

    private RefactoredSuite(ServiceProvider provider) => _provider = provider;

    public ServiceProvider Provider => _provider;

    public static RefactoredSuite Create(
        FrameworkConfig config,
        IOrdersApiClient? ordersOverride = null,
        params IChannelAdapter[] extraChannels)
    {
        // lab:begin Step 8 (challenge): compose the layered DI container with strict validation, default and extra channels, and optional orders override.
        var services = new ServiceCollection();
        FrameworkContainer.RegisterCore(services, config);
        services.AddSingleton<IChannelAdapter, EmailChannelAdapter>();
        services.AddSingleton<IChannelAdapter, SmsChannelAdapter>();
        foreach (var extra in extraChannels)
            services.AddSingleton<IChannelAdapter>(extra);
        services.AddTransient<ChannelRouter>();
        services.AddTransient<Tests.Refactored.CheckoutFlow>();
        if (ordersOverride is not null)
            FrameworkContainer.OverrideOrdersClient(services, ordersOverride);
        var provider = FrameworkContainer.BuildStrictProvider(services);
        return new RefactoredSuite(provider);
        // lab:end
    }

    public async Task<Tests.Refactored.SuiteRunReport> RunCheckoutAsync(string orderId, string channel)
    {
        // lab:begin Step 8 (challenge): execute CheckoutFlow inside a deterministic AsyncServiceScope.
        Tests.Refactored.SuiteRunReport? report = null;
        await TestScopeRunner.RunInScopeAsync(_provider, async sp =>
        {
            var flow = sp.GetRequiredService<Tests.Refactored.CheckoutFlow>();
            report = await flow.ExecuteAsync(orderId, channel);
        });
        return report!;
        // lab:end
    }

    public ValueTask DisposeAsync() => _provider.DisposeAsync();
}
