public static class Shards
{
    /// <summary>
    /// Spreads tests over parallel workers so that they finish at about the same time.
    /// - The result has exactly as many lists as there are workers, also when some stay empty. Fewer than 1 is an ArgumentOutOfRangeException.
    /// - The most expensive item goes first. Items with equal cost keep the order of the input.
    /// - Each item goes to the worker with the lowest total so far. The worker with the lower index wins a tie.
    /// - cost is called once for each item, because it may look up old results in a slow place.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<T>> Spread<T>(IEnumerable<T> items, Func<T, long> cost, int workers)
    {
        // lab:begin Challenge: fulfil the contract above.
        ArgumentOutOfRangeException.ThrowIfLessThan(workers, 1);
        var lists = Enumerable.Range(0, workers).Select(_ => new List<T>()).ToArray();
        var totals = new long[workers];
        foreach (var (item, price) in items.Select(i => (Item: i, Cost: cost(i))).OrderByDescending(p => p.Cost))
        {
            var free = Array.IndexOf(totals, totals.Min());
            lists[free].Add(item);
            totals[free] += price;
        }
        return lists;
        // lab:end
    }
}
