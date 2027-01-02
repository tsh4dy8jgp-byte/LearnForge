using MongoDB.Driver;

/// <summary>A database that exists for one test.</summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly IMongoClient client;

    /// <summary>
    /// The name starts with "lab_" and contains the start of the test name, so that you recognise it. Two tests, and two runs of one test, never share it.
    /// MongoDB allows at most 63 bytes and no spaces, dots, slashes, $ or quotation marks.
    /// </summary>
    public TestDatabase(IMongoClient client, string test)
    {
        // lab:begin Step 1: choose the name, and get the database.
        this.client = client;
        var safe = string.Concat(test.Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_'));
        Database = client.GetDatabase($"lab_{safe[..Math.Min(safe.Length, 40)]}_{Guid.NewGuid().ToString("N")[..12]}");
        // lab:end
    }

    public IMongoDatabase Database { get; }

    public async ValueTask DisposeAsync()
    {
        // lab:begin Step 1, second part: leave nothing behind.
        await client.DropDatabaseAsync(Database.DatabaseNamespace.DatabaseName);
        // lab:end
    }
}
