using Microsoft.EntityFrameworkCore;

/// <summary>
/// Test data for one test in a database that other tests use at the same time. Here a rollback is no help, because the shop
/// itself runs in another process and would not see the data.
/// - Add(customer) saves a customer at once, so that the shop can see it, and returns its id. The customer may already have orders.
/// - DisposeAsync deletes the customers that were added here and ALL of their orders, also those that the shop created later.
///   Nothing else may be deleted or changed.
/// - It works when the test or the shop has already deleted some of it.
/// - It works when the test changed the same rows in another context.
/// - When Add fails, the customers before it are still deleted, and the scope can go on.
/// - Every call uses a new context from "open", and disposes it. A second DisposeAsync does nothing.
/// </summary>
public sealed class DataScope(Func<Shop> open) : IAsyncDisposable
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public Task<int> Add(Customer customer) => throw new NotImplementedException();
    // lab:give public ValueTask DisposeAsync() => throw new NotImplementedException();
    private readonly List<int> customers = [];

    public async Task<int> Add(Customer customer)
    {
        await using var shop = open();
        shop.Add(customer);
        await shop.SaveChangesAsync();
        customers.Add(customer.Id);
        return customer.Id;
    }

    public async ValueTask DisposeAsync()
    {
        if (customers.Count == 0) return;
        await using var shop = open();
        // ExecuteDelete sends DELETE ... WHERE, and does not mind when a row is gone. Orders go first, because of the foreign key.
        await shop.Orders.Where(o => customers.Contains(o.CustomerId)).ExecuteDeleteAsync();
        await shop.Customers.Where(c => customers.Contains(c.Id)).ExecuteDeleteAsync();
        customers.Clear();
    }
    // lab:end
}
