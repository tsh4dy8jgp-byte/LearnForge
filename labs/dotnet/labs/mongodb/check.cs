using Labs.Checks;
using Microsoft.Extensions.Time.Testing;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

/// <summary>A database of the check itself.</summary>
public sealed class Server : IAsyncDisposable
{
    public readonly MongoClient Client;
    public readonly IMongoDatabase Database;
    public Server()
    {
        var settings = MongoClientSettings.FromConnectionString(MongoContainer.Address());
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(30);
        Client = new(settings);
        Database = Client.GetDatabase("lab_check_" + Guid.NewGuid().ToString("N")[..12]);
        Database.RunCommand<BsonDocument>(new BsonDocument("ping", 1));
    }
    public IMongoCollection<ShopOrder> Orders => Database.GetCollection<ShopOrder>("orders");
    public async ValueTask DisposeAsync() => await Client.DropDatabaseAsync(Database.DatabaseNamespace.DatabaseName);
}

public static class Step1
{
    public static async Task Run()
    {
        await using var server = new Server();
        const string Test = "Checkout \"fast\" / with $5 off. And a name that is much longer than any database name may be";
        var first = new TestDatabase(server.Client, Test);
        await using var second = new TestDatabase(server.Client, Test);
        var name = first.Database.DatabaseNamespace.DatabaseName;
        Check.That(name.StartsWith("lab_Checkout"), "a name that starts with lab_Checkout", name, "TestDatabase");
        Check.That(name.Length <= 63, "at most 63 bytes", $"{name.Length}", "TestDatabase");
        Check.That(name != second.Database.DatabaseNamespace.DatabaseName, "another name for the second database", name, "TestDatabase: a part that is always new");
        try { await first.Database.GetCollection<BsonDocument>("x").InsertOneAsync([]); }
        catch (MongoCommandException error) { Check.Fail("a name that the server accepts", error.Message, "TestDatabase: replace the characters that are not allowed"); }
        await second.Database.GetCollection<BsonDocument>("x").InsertOneAsync([]);
        await first.DisposeAsync();
        var names = await (await server.Client.ListDatabaseNamesAsync()).ToListAsync();
        Check.That(!names.Contains(name), "the database is gone after the test", "it still exists", "DisposeAsync");
        Check.That(names.Contains(second.Database.DatabaseNamespace.DatabaseName), "the database of the other test is still there", "it is gone", "DisposeAsync: only your own");
    }
}

public static class Step2
{
    public static async Task Run()
    {
        await using var server = new Server();
        await server.Orders.InsertManyAsync([new() { Number = "a", State = "paid", Total = 20 }, new() { Number = "b", State = "paid", Total = 100 }, new() { Number = "c", State = "open", Total = 500 }, new() { Number = "d", State = "paid", Total = 19.99m }]);
        Check.Sequence(["b", "a"], await Queries.Paid(server.Orders, 20), "the paid orders from 20, highest first", "Paid");
    }
}

public static class Step3
{
    public static void Run()
    {
        ShopOrder order;
        try { order = BsonSerializer.Deserialize<ShopOrder>("""{ "_id": "1", "State": "open", "Total": { "$numberDecimal": "9.90" }, "Channel": "app" }"""); }
        catch (FormatException error) { Check.Fail("an order with the unknown field Channel can be read", error.Message, "ShopOrder: an attribute on the class"); return; }
        Check.Equal(9.90m, order.Total, "the total", "ShopOrder");
        Check.Equal("EUR", order.Currency, "the currency of an old order without this field", "ShopOrder: the default of the property");
        Check.Equal("USD", BsonSerializer.Deserialize<ShopOrder>("""{ "_id": "2", "Currency": "USD" }""").Currency, "the currency of a new order", "ShopOrder");
    }
}

public static class Step4
{
    public static void Run()
    {
        foreach (var time in new[] { new DateTime(2027, 2, 1, 9, 0, 0, DateTimeKind.Utc).AddTicks(1234567), new DateTime(2027, 2, 1, 9, 0, 0, DateTimeKind.Local).AddTicks(9999) })
        {
            var back = BsonSerializer.Deserialize<ShopOrder>(new ShopOrder { Number = "1", Created = time }.ToBson()).Created;
            var expected = Queries.AsStored(time);
            Check.Equal(back.ToString("O"), expected.ToString("O"), $"{time:O} after saving and loading", "AsStored: UTC, whole milliseconds");
        }
    }
}

public static class Step5
{
    public static async Task Run()
    {
        await using var server = new Server();
        await server.Orders.InsertManyAsync([
            new() { Number = "1", Lines = [new() { Sku = "tea", Quantity = 1 }, new() { Sku = "cup", Quantity = 9 }] },
            new() { Number = "2", Lines = [new() { Sku = "cup", Quantity = 1 }, new() { Sku = "tea", Quantity = 5 }] },
            new() { Number = "3", Lines = [new() { Sku = "tea", Quantity = 4 }] }]);
        Check.Sequence(["2"], await Queries.WithLine(server.Orders, "tea", 5), "the orders with at least 5 tea. Order 1 has 1 tea and 9 cups", "WithLine: ElemMatch asks one line for both");
    }
}

public static class Step6
{
    public static async Task Run()
    {
        await using var server = new Server();
        var products = server.Database.GetCollection<Product>("products");
        await products.InsertOneAsync(new() { Sku = "tea", Stock = 10 });
        Check.Equal(false, await Queries.Reserve(products, "tea", 11), "11 of 10 pieces", "Reserve");
        var answers = await Task.WhenAll(Enumerable.Range(0, 40).Select(_ => Task.Run(() => Queries.Reserve(products, "tea", 1))));
        Check.Equal(10, answers.Count(a => a), "the callers who got one of 10 pieces, when 40 asked at the same time", "Reserve: put the condition into the update");
        Check.Equal(0, (await products.Find(p => p.Sku == "tea").SingleAsync()).Stock, "the stock afterwards", "Reserve: Inc");
    }
}

public static class Step7
{
    public static async Task Run()
    {
        await using var server = new Server();
        Check.Equal(true, await Queries.SaveOnce(server.Orders, new() { Number = "1", Total = 5 }), "a new number", "SaveOnce");
        try { Check.Equal(false, await Queries.SaveOnce(server.Orders, new() { Number = "1", Total = 99 }), "a number that exists", "SaveOnce"); }
        catch (MongoWriteException) { Check.Fail("false for a number that exists", "a MongoWriteException", "SaveOnce: catch it, and look at the category of its WriteError"); }
        Check.Equal(5m, (await server.Orders.Find(o => o.Number == "1").SingleAsync()).Total, "the total of the saved order", "SaveOnce: do not replace it");
        await server.Database.CreateCollectionAsync("strict", new CreateCollectionOptions<ShopOrder> { Validator = Builders<ShopOrder>.Filter.Gt(o => o.Total, 0) });
        await Check.ThrowsAsync<MongoWriteException>(() => Queries.SaveOnce(server.Database.GetCollection<ShopOrder>("strict"), new() { Number = "2", Total = 0 }), "an order that the server refuses for another reason", "SaveOnce: false only for a duplicate");
    }
}

public static class Step8
{
    public static async Task Run()
    {
        await using var server = new Server();
        // The server deletes by its own clock, so the invented one runs a day ahead.
        var clock = new FakeTimeProvider(new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1)));
        var raw = server.Database.GetCollection<BsonDocument>("orders");
        await server.Orders.InsertOneAsync(new() { Number = "real", Total = 1 });
        var mine = new TestOrders(server.Orders, "run-1", TimeSpan.FromHours(2), clock);
        var crashed = new TestOrders(server.Orders, "run-0", TimeSpan.FromHours(1), clock);
        await mine.Prepare();
        await mine.Prepare();
        var index = (await (await raw.Indexes.ListAsync()).ToListAsync()).FirstOrDefault(i => i["key"].AsBsonDocument.Contains("ExpiresAt"));
        Check.That(index is not null, "an index on ExpiresAt", "none", "Prepare");
        Check.Equal(0.0, index!.GetValue("expireAfterSeconds", -1).ToDouble(), "the seconds after ExpiresAt at which the server deletes a document", "Prepare: ExpireAfter");

        await mine.Add(new() { Number = "m1", Total = 9.9m });
        await mine.Add(new() { Number = "m2", Total = 5 });
        await crashed.Add(new() { Number = "c1", Total = 7 });
        Check.Equal(9.9m, (await server.Orders.Find(o => o.Number == "m1").SingleAsync()).Total, "the total that the shop reads", "Add");
        var document = await raw.Find(new BsonDocument("_id", "m1")).SingleAsync();
        Check.Equal("run-1", document.GetValue("TestRun", BsonNull.Value).ToString(), "the field TestRun", "Add");
        Check.Equal(BsonType.DateTime, document.GetValue("ExpiresAt", BsonNull.Value).BsonType, "the type of the field ExpiresAt", "Add: the server can only compare and expire real dates");
        Check.Equal(clock.GetUtcNow().UtcDateTime.AddHours(2), document.GetValue("ExpiresAt", DateTime.MinValue).ToUniversalTime(), "the field ExpiresAt", "Add");

        Check.Equal(0L, await mine.Sweep(), "what Sweep deletes before anything has expired", "Sweep");
        clock.Advance(TimeSpan.FromHours(1));
        Check.Equal(1L, await mine.Sweep(), "what Sweep deletes exactly when the crashed run expires", "Sweep: at this time, not after it");
        await server.Orders.UpdateOneAsync(o => o.Number == "m2", Builders<ShopOrder>.Update.Set(o => o.State, "paid"));
        var other = new TestOrders(server.Orders, "run-2", TimeSpan.FromHours(2), clock);
        await other.Add(new() { Number = "o1" });
        await mine.DisposeAsync();
        Check.Sequence(["o1", "real"], (await server.Orders.Find(_ => true).Project(o => o.Number).ToListAsync()).Order(), "the orders after the test", "DisposeAsync: those of this run");
    }
}
