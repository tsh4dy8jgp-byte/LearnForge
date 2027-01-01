using Microsoft.EntityFrameworkCore;

public class Customer
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Email { get; set; }
    public List<Order> Orders { get; } = [];
}

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string State { get; set; } = "open";
    /// <summary>In cents: whole numbers add up the same in every database. SQLite would store a decimal as text.</summary>
    public int Cents { get; set; }
}

/// <summary>The database of the shop under test. It is complete, and you do not need to change it.</summary>
public class Shop(DbContextOptions<Shop> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Customer>().HasIndex(c => c.Email).IsUnique();
        // A customer with orders cannot be deleted: the orders have to go first.
        model.Entity<Order>().HasOne(o => o.Customer).WithMany(c => c.Orders).OnDelete(DeleteBehavior.Restrict);
    }
}
