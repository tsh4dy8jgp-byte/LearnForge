using NUnit.Framework;

/// <summary>Collects failed checks. At the end there is one failure: "2 checks failed", and below it "1. ..." and "2. ...".</summary>
public sealed class Soft : IDisposable
{
    // lab:begin Step 5: collect in Check, and report in Dispose.
    // lab:give public void Check(Action assertion) => assertion();
    // lab:give public void Dispose() => throw new NotImplementedException();
    private readonly List<string> failures = [];

    public void Check(Action assertion)
    {
        try { assertion(); }
        catch (AssertionException error) { failures.Add(error.Message.Trim()); }
    }

    public void Dispose()
    {
        if (failures.Count > 0) throw new AssertionException($"{failures.Count} checks failed\n" + string.Join("\n", failures.Select((f, i) => $"{i + 1}. {f}")));
    }
    // lab:end
}
