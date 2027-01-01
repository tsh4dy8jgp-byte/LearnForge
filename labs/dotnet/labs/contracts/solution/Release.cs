/// <summary>The result of one verification: does this version of the provider keep the contract of this version of the consumer?</summary>
public record ContractResult(string Consumer, string ConsumerVersion, string Provider, string ProviderVersion, bool Passed);

/// <summary>
/// Answers the question before each release. The result is the list of reasons against it, sorted. An empty list means yes.
/// - running says which version of each service runs in the target environment. Other versions do not matter.
/// - As a consumer: each provider that any version of this service has a contract with must fit in the version that runs there.
///   When it does not run there: "shop 6 needs price-api, which does not run there"
/// - As a provider: each consumer that runs there must fit. A consumer that does not run there does not matter.
/// - A failed verification: "shop 6 and price-api 1: broken". The consumer comes first.
/// - No verification for this pair: "shop 5 and price-api 2: not verified". That is a reason too.
/// </summary>
public static class Release
{
    public static IReadOnlyList<string> MayDeploy(string name, string version, IReadOnlyList<ContractResult> contracts, IReadOnlyDictionary<string, string> running)
    {
        // lab:begin Challenge: fulfil the contract above.
        var reasons = new List<string>();
        foreach (var contract in contracts.Where(c => c.Consumer == name).DistinctBy(c => c.Provider))
            if (running.TryGetValue(contract.Provider, out var provider)) Ask(name, version, contract.Provider, provider);
            else reasons.Add($"{name} {version} needs {contract.Provider}, which does not run there");
        foreach (var contract in contracts.Where(c => c.Provider == name).DistinctBy(c => c.Consumer))
            if (running.TryGetValue(contract.Consumer, out var consumer)) Ask(contract.Consumer, consumer, name, version);
        return reasons.Order(StringComparer.Ordinal).ToArray();

        void Ask(string consumer, string consumerVersion, string provider, string providerVersion)
        {
            var result = contracts.LastOrDefault(c => (c.Consumer, c.ConsumerVersion, c.Provider, c.ProviderVersion) == (consumer, consumerVersion, provider, providerVersion));
            if (result is null) reasons.Add($"{consumer} {consumerVersion} and {provider} {providerVersion}: not verified");
            else if (!result.Passed) reasons.Add($"{consumer} {consumerVersion} and {provider} {providerVersion}: broken");
        }
        // lab:end
    }
}
