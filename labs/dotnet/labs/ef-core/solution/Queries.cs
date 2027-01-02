using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

public sealed record OpenTotal(string Customer, int Orders, int Cents);

public static class Queries
{
    /// <summary>Saves a customer with one open order for each amount, in one call of SaveChanges. Returns the id of the customer.</summary>
    public static int AddCustomer(Shop shop, string name, params int[] cents)
    {
        // lab:begin Step 2: put the orders into the list of the customer. EF Core finds the keys itself.
        var customer = new Customer { Name = name, Email = $"{name}@shop.test" };
        customer.Orders.AddRange(cents.Select(c => new Order { Cents = c }));
        shop.Add(customer);
        shop.SaveChanges();
        return customer.Id;
        // lab:end
    }

    /// <summary>The state of an order as the database has it now, whatever this context has loaded before.</summary>
    public static string StateInDatabase(Shop shop, int orderId)
    {
        // lab:begin Step 3: a context remembers every object it has loaded.
        // lab:give return shop.Orders.Single(o => o.Id == orderId).State;
        return shop.Orders.AsNoTracking().Single(o => o.Id == orderId).State;
        // lab:end
    }

    /// <summary>"ana: 2 orders" for every customer, in the order of the names.</summary>
    public static string[] OrderCounts(Shop shop)
    {
        // lab:begin Step 4: this asks the database once for the customers, and then once more for each customer.
        // lab:give return shop.Customers.OrderBy(c => c.Name).ToList()
        // lab:give     .Select(c => $"{c.Name}: {shop.Orders.Count(o => o.CustomerId == c.Id)} orders").ToArray();
        return shop.Customers.OrderBy(c => c.Name).Select(c => new { c.Name, c.Orders.Count }).ToList()
            .Select(c => $"{c.Name}: {c.Count} orders").ToArray();
        // lab:end
    }

    /// <summary>Number and sum of the open orders for each customer who has any, the highest sum first. The database does the counting.</summary>
    public static OpenTotal[] OpenTotals(Shop shop)
    {
        // lab:begin Step 5: filter, group and add up before you load anything.
        return shop.Orders.Where(o => o.State == "open")
            .GroupBy(o => o.Customer!.Name)
            .Select(g => new { Name = g.Key, Count = g.Count(), Cents = g.Sum(o => o.Cents) })
            .OrderByDescending(t => t.Cents)
            .AsEnumerable().Select(t => new OpenTotal(t.Name, t.Count, t.Cents)).ToArray();
        // lab:end
    }

    /// <summary>Saves a customer. Returns false when the email is taken already. Every other failure reaches the caller.</summary>
    public static bool TryRegister(Shop shop, Customer customer)
    {
        // lab:begin Step 6: let the unique index decide, and look at the reason of the DbUpdateException.
        shop.Add(customer);
        try { shop.SaveChanges(); return true; }
        // 2067 is SQLITE_CONSTRAINT_UNIQUE. Other databases have other numbers.
        catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            shop.Entry(customer).State = EntityState.Detached;
            return false;
        }
        // lab:end
    }

    /// <summary>Runs a test and takes back everything it saved, also after a failure.</summary>
    public static void WithRollback(Shop shop, Action<Shop> test)
    {
        // lab:begin Step 7: a transaction that is never committed.
        using var transaction = shop.Database.BeginTransaction();
        try { test(shop); }
        finally
        {
            transaction.Rollback();
            shop.ChangeTracker.Clear();
        }
        // lab:end
    }
}
