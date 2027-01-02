using System.Data.Common;
using Labs.Checks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

/// <summary>A database of the check itself, which counts the commands.</summary>
public sealed class Db : IDisposable
{
    private sealed class Counter : DbCommandInterceptor
    {
        public readonly List<string> Commands = [];
        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result) { Commands.Add(command.CommandText); return result; }
    }
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly Counter counter = new();
    public List<string> Commands => counter.Commands;
    public int Opened, Closed;
    public Db() { connection.Open(); using var shop = Open(); shop.Database.EnsureCreated(); Commands.Clear(); Opened = Closed = 0; }
    private sealed class Counted(DbContextOptions<Shop> options, Db db) : Shop(options)
    {
        private bool closed;
        private void Close() { if (!closed) db.Closed++; closed = true; }
        public override void Dispose() { Close(); base.Dispose(); }
        public override ValueTask DisposeAsync() { Close(); return base.DisposeAsync(); }
    }
    public Shop Open() { Opened++; return new Counted(new DbContextOptionsBuilder<Shop>().UseSqlite(connection).AddInterceptors(counter).Options, this); }
    public int Add(string name, params (string State, int Cents)[] orders)
    {
        using var shop = Open();
        var customer = new Customer { Name = name, Email = name + "@own.test" };
        customer.Orders.AddRange(orders.Select(o => new Order { State = o.State, Cents = o.Cents }));
        shop.Add(customer);
        shop.SaveChanges();
        Commands.Clear();
        return customer.Id;
    }
    public void Dispose() => connection.Dispose();
}

public static class Step1
{
    public static void Run()
    {
        using var first = new TestDb();
        using var second = new TestDb();
        try
        {
            using (var shop = first.Open()) { shop.Add(new Customer { Name = "ana", Email = "a@x.test" }); shop.SaveChanges(); }
        }
        catch (DbUpdateException error) { Check.Fail("a customer can be saved", error.InnerException!.Message, "TestDb: open the connection, then EnsureCreated"); }
        using var again = first.Open();
        Check.Equal(1, again.Customers.Count(), "the customers that a second context finds", "TestDb: all contexts share the open connection");
        using var other = second.Open();
        Check.Equal(0, other.Customers.Count(), "the customers in the database of another test", "TestDb");
    }
}

public static class Step2
{
    public static void Run()
    {
        using var db = new Db();
        int id;
        using (var shop = db.Open()) id = Queries.AddCustomer(shop, "ana", 500, 700);
        using var check = db.Open();
        var ana = check.Customers.Include(c => c.Orders).SingleOrDefault(c => c.Id == id);
        Check.That(ana is not null, $"a customer with the returned id {id}", "none in the database", "AddCustomer: the id is known after SaveChanges");
        Check.Equal("ana", ana!.Name, "the name", "AddCustomer");
        Check.Sequence([(500, "open"), (700, "open")], ana.Orders.OrderBy(o => o.Cents).Select(o => (o.Cents, o.State)), "the orders of the customer", "AddCustomer");
    }
}

public static class Step3
{
    public static void Run()
    {
        using var db = new Db();
        db.Add("ana", ("open", 500));
        using var test = db.Open();
        var order = test.Orders.Single();
        using (var app = db.Open()) { app.Orders.Single().State = "paid"; app.SaveChanges(); }
        Check.Equal("paid", Queries.StateInDatabase(test, order.Id), "the state after another context has changed it", "StateInDatabase: the query runs, but the context returns the object it already has");
    }
}

public static class Step4
{
    public static void Run()
    {
        using var db = new Db();
        db.Add("cid"); db.Add("ana", ("open", 1), ("paid", 2)); db.Add("ben", ("paid", 3));
        using var shop = db.Open();
        Check.Sequence(["ana: 2 orders", "ben: 1 orders", "cid: 0 orders"], Queries.OrderCounts(shop), "the lines", "OrderCounts: customers without orders too");
        Check.Equal(1, db.Commands.Count, "the number of SQL commands for three customers", "OrderCounts: let one query bring the numbers too");
    }
}

public static class Step5
{
    public static void Run()
    {
        using var db = new Db();
        db.Add("ana", ("open", 500), ("open", 700), ("paid", 9000)); db.Add("ben", ("open", 3000)); db.Add("cid", ("paid", 100));
        using var shop = db.Open();
        Check.Sequence([new OpenTotal("ben", 1, 3000), new("ana", 2, 1200)], Queries.OpenTotals(shop), "the totals", "OpenTotals: open orders only, the highest sum first");
        Check.Equal(1, db.Commands.Count, "the number of SQL commands", "OpenTotals");
        Check.That(db.Commands[0].Contains("GROUP BY"), "SQL that groups in the database", db.Commands[0], "OpenTotals: what stands before ToList or AsEnumerable runs in the database");
    }
}

public static class Step6
{
    public static void Run()
    {
        using var db = new Db();
        using (var shop = db.Open())
        {
            Check.Equal(true, Queries.TryRegister(shop, new() { Name = "ana", Email = "a@x.test" }), "a new email", "TryRegister");
            try { Check.Equal(false, Queries.TryRegister(shop, new() { Name = "eve", Email = "a@x.test" }), "an email that is taken", "TryRegister"); }
            catch (DbUpdateException) { Check.Fail("false for an email that is taken", "a DbUpdateException", "TryRegister: catch it, and look at its InnerException"); }
            try { Check.Equal(true, Queries.TryRegister(shop, new() { Name = "ben", Email = "b@x.test" }), "a new email after a refused one", "TryRegister: the context still holds the refused customer"); }
            catch (DbUpdateException) { Check.Fail("a new email works after a refused one", "a DbUpdateException", "TryRegister: the context still holds the refused customer"); }
        }
        using (var shop = db.Open())
            try { Check.Equal(false, Queries.TryRegister(shop, new() { Name = "ben", Email = "b@x.test" }), "a taken email in a new context", "TryRegister"); }
            catch (DbUpdateException) { Check.Fail("false for a taken email", "a DbUpdateException", "TryRegister"); }
        using (var shop = db.Open())
            Check.Throws<DbUpdateException>(() => Queries.TryRegister(shop, new() { Name = null!, Email = "c@x.test" }), "a customer without a name, which breaks another rule", "TryRegister: false only for the unique index");
    }
}

public static class Step7
{
    public static void Run()
    {
        using var db = new Db();
        using var shop = db.Open();
        var seen = -1;
        Queries.WithRollback(shop, s => { s.Add(new Customer { Name = "ana", Email = "a@x.test" }); s.SaveChanges(); seen = s.Customers.Count(); });
        Check.Equal(1, seen, "the customers that the test sees itself", "WithRollback");
        Check.Equal(0, shop.Customers.Count(), "the customers after the test", "WithRollback: Rollback, and no Commit");
        Check.Equal(0, shop.ChangeTracker.Entries().Count(), "the objects that the context still remembers", "WithRollback: ChangeTracker.Clear, or the next test sees objects without rows");
        Check.Throws<TimeoutException>(() => Queries.WithRollback(shop, s => { s.Add(new Customer { Name = "ben", Email = "b@x.test" }); s.SaveChanges(); throw new TimeoutException(); }), "a test that fails", "WithRollback: the failure must be visible");
        Check.Equal((0, 0), (shop.Customers.Count(), shop.ChangeTracker.Entries().Count()), "the customers and the remembered objects after a failed test", "WithRollback: finally");
    }
}

public static class Step9
{
    public static async Task Run()
    {
        using var db = new Db();
        var foreign = db.Add("foreign", ("open", 1), ("paid", 2));
        db.Opened = db.Closed = 0;
        int ana, ben, cid;
        var scope = new DataScope(db.Open);
        var order = new Customer { Name = "ana", Email = "a@x.test" };
        order.Orders.Add(new() { Cents = 5 });
        ana = await scope.Add(order);
        ben = await scope.Add(new() { Name = "ben", Email = "b@x.test" });
        cid = await scope.Add(new() { Name = "cid", Email = "c@x.test" });
        await Check.ThrowsAsync<DbUpdateException>(() => scope.Add(new() { Name = "eve", Email = "a@x.test" }), "adding an email that is taken", "Add: the test must see the failure");
        var dan = await scope.Add(new() { Name = "dan", Email = "d@x.test" });
        using (var app = db.Open())
        {
            Check.Equal(5, app.Customers.Count(), "the customers that the shop sees before the end", "Add: save at once");
            app.Add(new Order { CustomerId = ben, Cents = 77 });
            app.Customers.Single(c => c.Id == ana).Name = "changed";
            app.Remove(app.Customers.Single(c => c.Id == cid));
            app.SaveChanges();
        }
        try { await scope.DisposeAsync(); }
        catch (DbUpdateConcurrencyException) { Check.Fail("a row that is already gone is no problem", "a DbUpdateConcurrencyException", "DisposeAsync: ExecuteDelete does not count rows"); }
        catch (Exception error) when (error is DbUpdateException or SqliteException) { Check.Fail("everything can be deleted", (error.InnerException ?? error).Message, "DisposeAsync: the shop has added an order. Orders go first"); }
        using var after = db.Open();
        Check.Sequence([foreign], after.Customers.Select(c => c.Id), "the customers after the test", "DisposeAsync: all of your own, and no others");
        Check.Sequence([1, 2], after.Orders.Select(o => o.Cents).OrderBy(c => c), "the orders after the test", "DisposeAsync");
        db.Commands.Clear();
        var before = db.Opened;
        await scope.DisposeAsync();
        Check.Equal(0, db.Opened - before, "the contexts that a second DisposeAsync opens", "DisposeAsync: twice");
        Check.Equal(db.Opened - 1, db.Closed, "the contexts that were closed again", "DataScope: dispose each context");
    }
}

public static class Step8
{
    public static void Run()
    {
        using var fast = new Shop(new DbContextOptionsBuilder<Shop>().UseInMemoryDatabase("green").Options);
        Invoices.PlaceOrder(fast, "ana@shop.test", 500);
        Check.Equal(1, fast.Orders.Count(), "orders with the in-memory provider", "PlaceOrder");

        using var db = new TestDb();
        void Place(int cents)
        {
            using var shop = db.Open();
            try { Invoices.PlaceOrder(shop, "ana@shop.test", cents); }
            catch (DbUpdateException error) { Check.Fail("an order on a real database, as with the in-memory provider", error.InnerException?.Message ?? error.Message, "PlaceOrder: to which customer does the order belong?"); }
        }
        Place(500);
        Place(700);
        using var look = db.Open();
        Check.Equal((1, 1200), (look.Customers.Count(), look.Orders.Sum(o => o.Cents)), "customers, and the sum after two orders of one customer", "PlaceOrder: use the customer that exists");
    }
}

public static class Step10
{
    public static async Task Run()
    {
        using var testDb = new TestDb();
        await using var seed = testDb.Open();
        var customer = new Customer { Name = "Ada", Email = "ada@shop.test" };
        var order = new Order { State = "open", Cents = 500 };
        customer.Orders.Add(order);
        seed.Customers.Add(customer);
        await seed.SaveChangesAsync();

        var options = new DbContextOptionsBuilder<Shop>().UseSqlite(seed.Database.GetDbConnection()).Options;
        await seed.Database.ExecuteSqlRawAsync("UPDATE Orders SET State = 'paid' WHERE Id = {0}", order.Id);
        Check.Equal("paid", await Memory.VerifyStateAsync(options, order.Id), "the persisted order state read from a fresh untracked context", "Memory.VerifyStateAsync");
        Check.Equal(null, await Memory.VerifyStateAsync(options, order.Id + 999), "missing order state", "Memory.VerifyStateAsync");
    }
}
