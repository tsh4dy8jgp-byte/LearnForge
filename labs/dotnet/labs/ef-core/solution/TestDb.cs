using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

/// <summary>An empty shop database in memory for one test. Two of them share nothing.</summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public TestDb()
    {
        // lab:begin Step 1: the database lives as long as its connection is open. Then create the tables.
        connection.Open();
        using var shop = Open();
        shop.Database.EnsureCreated();
        // lab:end
    }

    /// <summary>A new context on the same database, as every web request would have its own.</summary>
    public Shop Open() => new(new DbContextOptionsBuilder<Shop>().UseSqlite(connection).Options);

    public void Dispose() => connection.Dispose();
}
