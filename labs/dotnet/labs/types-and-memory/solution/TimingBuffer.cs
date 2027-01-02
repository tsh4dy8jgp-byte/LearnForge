/// <summary>
/// Keeps the last timings of a long run in a fixed amount of memory.
/// - new TimingBuffer(capacity) needs a capacity of at least 1, or throws ArgumentOutOfRangeException.
/// - Add(in timing) replaces the oldest timing when the buffer is full. It allocates nothing.
/// - Count is the number of timings held. buffer[0] is the oldest, buffer[Count - 1] the newest.
/// - The indexer returns a ref readonly, so reading copies nothing. Any other index throws ArgumentOutOfRangeException.
/// - TryGetSlowest(out timing) returns false when the buffer is empty. The older one wins a tie.
/// </summary>
public sealed class TimingBuffer
{
    // lab:begin Challenge: write the constructor, Add, Count, the indexer and TryGetSlowest.
    // lab:give
    private readonly TestTiming[] items;
    private int start;

    public TimingBuffer(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        items = new TestTiming[capacity];
    }

    public int Count { get; private set; }

    public ref readonly TestTiming this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
            return ref items[(start + index) % items.Length];
        }
    }

    public void Add(in TestTiming timing)
    {
        if (Count < items.Length)
        {
            items[(start + Count) % items.Length] = timing;
            Count++;
            return;
        }
        items[start] = timing;
        start = (start + 1) % items.Length;
    }

    public bool TryGetSlowest(out TestTiming slowest)
    {
        slowest = default;
        for (var i = 0; i < Count; i++)
            if (i == 0 || this[i].Milliseconds > slowest.Milliseconds) slowest = this[i];
        return Count > 0;
    }
    // lab:end
}
