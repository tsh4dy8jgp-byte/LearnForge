public sealed class ElementMissingException() : Exception("The element is missing.");

/// <summary>The two worst places of the pull request, without a browser.</summary>
public static class Repaired
{
    // lab:begin Step 5: a failure must reach the caller.
    // lab:give public static Task Upload(Func<string, Task> send, string path)
    // lab:give {
    // lab:give     Start();
    // lab:give     return Task.CompletedTask;
    // lab:give     async void Start() { try { await send(path); } catch (IOException) { } }
    // lab:give }
    public static async Task Upload(Func<string, Task> send, string path) => await send(path);
    // lab:end

    /// <summary>Some shops have no voucher field. Then the payment goes on without one. Every other failure is a failure.</summary>
    public static void Pay(Action enterVoucher, Action pay)
    {
        // lab:begin Step 5: this catch takes too much.
        // lab:give try
        // lab:give {
        // lab:give     enterVoucher();
        // lab:give     pay();
        // lab:give }
        // lab:give catch (Exception)
        // lab:give {
        // lab:give }
        try { enterVoucher(); }
        catch (ElementMissingException) { }
        pay();
        // lab:end
    }
}
