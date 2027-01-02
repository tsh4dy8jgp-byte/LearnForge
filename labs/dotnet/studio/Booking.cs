#:property PublishAot=false
// Run with dotnet run --file Booking.cs . No external packages.
using System.Text.Json;

foreach (var version in Enum.GetValues<Variant>())
foreach (bool reverse in new[] { false, true })
{
    var store = new Store(version);
    string first = reverse ? "blue" : "amber";
    string other = reverse ? "amber" : "blue";
    using var everyone = new CountdownEvent(2);
    var committed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    async Task Submit(string buyer)
    {
        everyone.Signal();
        await committed.Task;
        store.Reserve(buyer, buyer + "-1");
    }

    var workers = new[] { Submit(first), Submit(other) };
    everyone.Wait();
    // Both clients are ready. A reply is lost after commit, before clients reconcile.
    store.Reserve(first, first + "-1");
    committed.SetResult();
    await Task.WhenAll(workers);
    store.Reserve(first, first + "-2");
    var rows = store.Snapshot();
    var defects = new List<string>();
    if (rows.Select(r => r.Buyer).Distinct().Count() != 1 || rows.Any(r => r.Buyer != first))
        defects.Add("inventory");
    if (rows.GroupBy(r => r.Buyer).Any(g => g.Count() > 1))
        defects.Add("duplicate");
    if (rows.Count == 0 || rows.Any(r => r.Confirmations != 1))
        defects.Add("confirmation");
    Console.WriteLine(JsonSerializer.Serialize(new { first, version = version.ToString(), rows, defects }));
    string expected = version switch
    {
        Variant.Oversell => "inventory",
        Variant.NewTraceIsNewOrder => "duplicate",
        Variant.MissingReceipt => "confirmation",
        _ => ""
    };
    if (string.Join(",", defects) != expected)
        throw new Exception($"Unexpected verdict for {version} with {first} first");
}

// A separate contention check exercises the lock without prescribing a winner.
for (int i = 0; i < 50; i++)
{
    var store = new Store(Variant.Control);
    using var start = new Barrier(2);
    Task Compete(string buyer) => Task.Run(() =>
    {
        if (!start.SignalAndWait(TimeSpan.FromSeconds(10))) throw new TimeoutException();
        store.Reserve(buyer, buyer + "-1");
    });
    await Task.WhenAll(Compete("amber"), Compete("blue"));
    var winner = store.Snapshot().Single();
    store.Reserve(winner.Buyer, winner.Buyer + "-2");
    if (store.Snapshot().Single() != winner) throw new Exception("Replay modified the ledger");
}

enum Variant { Control, Oversell, NewTraceIsNewOrder, MissingReceipt }
record Receipt(string Buyer, string Trace, int Confirmations);
sealed class Store(Variant variant)
{
    readonly List<Receipt> ledger = [];
    readonly object gate = new();
    public void Reserve(string buyer, string trace)
    {
        lock (gate)
        {
            if (ledger.Any(r => r.Trace == trace)) return;
            bool existing = ledger.Any(r => r.Buyer == buyer);
            if (existing && variant != Variant.NewTraceIsNewOrder) return;
            if (!existing && ledger.Count > 0 && variant != Variant.Oversell) return;
            ledger.Add(new(buyer, trace, variant == Variant.MissingReceipt ? 0 : 1));
        }
    }
    public List<Receipt> Snapshot() { lock (gate) return [.. ledger]; }
}
