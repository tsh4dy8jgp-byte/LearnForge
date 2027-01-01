using PactNet.Exceptions;
using PactNet.Infrastructure.Outputters;
using PactNet.Verifier;

/// <summary>Runs in the build of the provider.</summary>
public static class PriceApiChecks
{
    public static void Verify(Uri service, FileInfo contract)
    {
        // lab:begin Step 5: all interactions of the file, each one with its state.
        using var verifier = new PactVerifier("price-api", new PactVerifierConfig { Outputters = [new Console2()] });
        verifier.WithHttpEndpoint(service)
            .WithFileSource(contract)
            .WithProviderStateUrl(new Uri(service, "/provider-states"))
            .Verify();
        // lab:end
    }

    public static bool SafeToRelease(Uri service, FileInfo contract)
    {
        // lab:begin Step 6: true when the service keeps the contract.
        if (!contract.Exists) throw new FileNotFoundException("There is no contract to check.", contract.FullName);
        try { Verify(service, contract); return true; }
        catch (PactVerificationFailedException) { return false; }
        // lab:end
    }

    private sealed class Console2 : IOutput { public void WriteLine(string line) => Console.WriteLine(line); }
}
