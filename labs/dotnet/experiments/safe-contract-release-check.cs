// Runs the cross-check "A safe contract release" of the course. "lab verify-course" substitutes each combination of the three
// slots, runs all 27 combinations against four situations, and compares stdout with the pack outcome table.
using System.Text.Json;

foreach (var situation in new[] { "additive-field", "renamed-field", "staging-price", "hotfix-v14" })
{
    var (contract, release) = RunSituation(situation);
    Console.WriteLine($"{situation}|Contract={contract}|Release={release}");
}

static (string Contract, string Release) RunSituation(string situation)
{
    if (situation == "additive-field")
    {
        var ok = ContractLab.Verify("""{"sku":"TEA","cents":450,"taxCents":45}""");
        return (ok ? "accepted" : "broken", ok ? "ships" : "blocked");
    }
    if (situation == "renamed-field")
    {
        var ok = ContractLab.Verify("""{"sku":"TEA","amount":450}""");
        var gate = ContractLab.GateAllows(providerValid: ok);
        return (ok ? "missed break" : "caught", gate ? "bad deploy" : "stopped");
    }
    if (situation == "staging-price")
    {
        var ok = ContractLab.Verify("""{"sku":"TEA","cents":499}""");
        return (ok ? "accepted" : "false alarm", ok ? "ships" : "blocked");
    }
    // hotfix-v14
    var (unfinishedShipped, regressedMain) = ContractLab.ReleaseHotfix();
    var c = unfinishedShipped ? "beta leaked" : "clean tag";
    var r = unfinishedShipped ? "wrong prod" : regressedMain ? "main regressed" : "safe hotfix";
    return (c, r);
}

static class ContractLab
{
    /* slot:matcher */
    /* slot:gate */
    /* slot:hotfix */
}
