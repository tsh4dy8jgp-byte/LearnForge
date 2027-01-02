// Runs the cross-check "A safe data seed" of the course. "lab verify-course" substitutes each combination of the three
// slots, runs all 27 combinations against four situations, and compares stdout with the pack outcome table.
using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

foreach (var situation in new[] { "orphan-order", "dup-email", "german-price", "bulk-update" })
{
    var (saved, seen) = await RunSituation(situation);
    Console.WriteLine($"{situation}|Saved={saved}|Seen={seen}");
}

static async Task<(string Saved, string Seen)> RunSituation(string situation)
{
    await using var sqlite = new SqliteConnection("Data Source=:memory:");
    await sqlite.OpenAsync();
    var dbOptions = SeedLab.Provider(sqlite);
    await using (var setup = new SeedDb(dbOptions))
        await setup.Database.EnsureCreatedAsync();

    try
    {
        if (situation == "orphan-order")
        {
            await using var ctx = new SeedDb(dbOptions);
            ctx.Orders.Add(new SeedOrder { CustomerId = 999, Cents = 500, Status = "open" });
            await ctx.SaveChangesAsync();
            return ("orphan saved", "broken fk");
        }
        if (situation == "dup-email")
        {
            await using var ctx = new SeedDb(dbOptions);
            ctx.Customers.Add(new SeedCustomer { Id = 1, Email = "ada@shop.test" });
            await ctx.SaveChangesAsync();
            ctx.Customers.Add(new SeedCustomer { Id = 2, Email = "ada@shop.test" });
            await ctx.SaveChangesAsync();
            return ("two users", "duplicate");
        }
        if (situation == "german-price")
        {
            var amount = SeedLab.ParsePrice("1.5");
            return (amount == 1.5m ? "1.5" : amount.ToString(CultureInfo.InvariantCulture), amount == 1.5m ? "exact" : "wrong value");
        }
        if (situation == "bulk-update")
        {
            await using var test = new SeedDb(dbOptions);
            var customer = new SeedCustomer { Id = 1, Email = "ada@shop.test" };
            var order = new SeedOrder { CustomerId = 1, Customer = customer, Cents = 500, Status = "open" };
            test.Customers.Add(customer);
            test.Orders.Add(order);
            await test.SaveChangesAsync();
            if (!test.Database.IsRelational()) return ("unsupported", "no sql");
            await test.Database.ExecuteSqlRawAsync("UPDATE Orders SET Status = 'paid' WHERE Id = {0}", order.Id);
            var status = await SeedLab.ReadStatus(test, dbOptions, order.Id);
            return ("paid", status);
        }
        return ("unknown", "unknown");
    }
    catch (DbUpdateException)
    {
        return ("refused", situation == "orphan-order" ? "fk enforced" : "unique enforced");
    }
}

static class SeedLab
{
    /* slot:provider */
    /* slot:verify */
    /* slot:culture */
}

class SeedCustomer
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public List<SeedOrder> Orders { get; } = [];
}

class SeedOrder
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public SeedCustomer? Customer { get; set; }
    public int Cents { get; set; }
    public string Status { get; set; } = "open";
}

class SeedDb(DbContextOptions<SeedDb> options) : DbContext(options)
{
    public DbSet<SeedCustomer> Customers => Set<SeedCustomer>();
    public DbSet<SeedOrder> Orders => Set<SeedOrder>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<SeedCustomer>().HasIndex(c => c.Email).IsUnique();
        model.Entity<SeedOrder>().HasOne(o => o.Customer).WithMany(c => c.Orders).OnDelete(DeleteBehavior.Restrict);
    }
}
