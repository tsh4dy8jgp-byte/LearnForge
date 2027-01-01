using MongoDB.Bson;
using MongoDB.Driver;

/// <summary>
/// Orders for tests in a database that real testers use as well. Some test runs crash and never clean up.
/// - Add(order) stores the order so that the shop can read it, with two more fields: TestRun (the text runId) and ExpiresAt (the time of the clock plus "keep").
/// - DisposeAsync deletes the orders of this run, also those that the shop has changed since. Nothing else.
/// - Sweep() deletes the orders of every run whose ExpiresAt is not after the time of the clock, and returns how many. Orders without the field stay.
/// - Prepare() makes the server do the same by itself: an index on ExpiresAt that deletes a document at this time. Calling it again is allowed.
/// </summary>
public sealed class TestOrders(IMongoCollection<ShopOrder> orders, string runId, TimeSpan keep, TimeProvider clock) : IAsyncDisposable
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public Task Prepare() => throw new NotImplementedException();
    // lab:give public Task Add(ShopOrder order) => throw new NotImplementedException();
    // lab:give public Task<long> Sweep() => throw new NotImplementedException();
    // lab:give public ValueTask DisposeAsync() => throw new NotImplementedException();
    // The same collection, seen as plain documents, because ShopOrder does not have the two fields.
    private readonly IMongoCollection<BsonDocument> documents = orders.Database.GetCollection<BsonDocument>(orders.CollectionNamespace.CollectionName);
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public Task Prepare() => documents.Indexes.CreateOneAsync(
        new CreateIndexModel<BsonDocument>(Builders<BsonDocument>.IndexKeys.Ascending("ExpiresAt"), new CreateIndexOptions { ExpireAfter = TimeSpan.Zero }));

    public Task Add(ShopOrder order)
    {
        var document = order.ToBsonDocument();
        document["TestRun"] = runId;
        document["ExpiresAt"] = Now + keep;
        return documents.InsertOneAsync(document);
    }

    public async Task<long> Sweep() => (await documents.DeleteManyAsync(Builders<BsonDocument>.Filter.Lte("ExpiresAt", Now))).DeletedCount;

    public async ValueTask DisposeAsync() => await documents.DeleteManyAsync(Builders<BsonDocument>.Filter.Eq("TestRun", runId));
    // lab:end
}
