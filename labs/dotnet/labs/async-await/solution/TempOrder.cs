/// <summary>An order that exists for one test: await using var order = await TempOrder.Create(orders);</summary>
// lab:begin Step 7: a constructor cannot await, and Dispose cannot either.
// lab:give public sealed class TempOrder
// lab:give {
// lab:give     public int Id => throw new NotImplementedException();
// lab:give     public static Task<TempOrder> Create(IOrders orders) => throw new NotImplementedException();
// lab:give }
public sealed class TempOrder : IAsyncDisposable
{
    private readonly IOrders orders;
    private TempOrder(IOrders orders, int id) => (this.orders, Id) = (orders, id);

    public int Id { get; }

    public static async Task<TempOrder> Create(IOrders orders) => new(orders, await orders.Create());

    public async ValueTask DisposeAsync() => await orders.Delete(Id);
}
// lab:end
