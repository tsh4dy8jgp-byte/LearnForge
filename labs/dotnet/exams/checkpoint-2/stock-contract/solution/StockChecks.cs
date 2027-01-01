using PactNet.Exceptions;
using PactNet.Verifier;

/// <summary>Runs in the build of stock-api.</summary>
public static class StockChecks
{
    public static bool KeepsContract(Uri service, FileInfo contract)
    {
        // lab:begin Step 4: verify the contract against the service.
        if (!contract.Exists) throw new FileNotFoundException("No contract.", contract.FullName);
        using var verifier = new PactVerifier("stock-api");
        try
        {
            verifier.WithHttpEndpoint(service).WithFileSource(contract).WithProviderStateUrl(new Uri(service, "/provider-states")).Verify();
            return true;
        }
        catch (PactVerificationFailedException) { return false; }
        // lab:end
    }
}
