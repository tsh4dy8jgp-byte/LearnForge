using MongoDB.Driver;

public static class Queries
{
    /// <summary>The numbers of the paid orders with at least this total, the highest total first. The server filters and sorts.</summary>
    public static async Task<List<string>> Paid(IMongoCollection<ShopOrder> orders, decimal least)
    {
        // lab:begin Step 2: Find, Sort and Project.
        return await orders.Find(o => o.State == "paid" && o.Total >= least)
            .SortByDescending(o => o.Total).Project(o => o.Number).ToListAsync();
        // lab:end
    }

    /// <summary>A time as MongoDB gives it back: in UTC, and without the part below one millisecond. Use it for what a test expects.</summary>
    public static DateTime AsStored(DateTime time)
    {
        // lab:begin Step 4: a DateTime has ticks of 100 nanoseconds, a BSON date has milliseconds.
        var utc = time.ToUniversalTime();
        return utc.AddTicks(-(utc.Ticks % TimeSpan.TicksPerMillisecond));
        // lab:end
    }

    /// <summary>The numbers of the orders with a line that has this article AND at least this quantity, sorted.</summary>
    public static async Task<List<string>> WithLine(IMongoCollection<ShopOrder> orders, string sku, int least)
    {
        // lab:begin Step 5: this finds orders in which one line has the article, and any line has the quantity.
        // lab:give var filter = Builders<ShopOrder>.Filter.Eq("Lines.Sku", sku) & Builders<ShopOrder>.Filter.Gte("Lines.Quantity", least);
        // lab:give return await orders.Find(filter).SortBy(o => o.Number).Project(o => o.Number).ToListAsync();
        var filter = Builders<ShopOrder>.Filter.ElemMatch(o => o.Lines, line => line.Sku == sku && line.Quantity >= least);
        return await orders.Find(filter).SortBy(o => o.Number).Project(o => o.Number).ToListAsync();
        // lab:end
    }

    /// <summary>Takes some pieces from the stock. False when there are not enough. Many callers may do this at the same moment.</summary>
    public static async Task<bool> Reserve(IMongoCollection<Product> products, string sku, int pieces)
    {
        // lab:begin Step 6: between reading and writing, others read the same number.
        // lab:give var product = await products.Find(p => p.Sku == sku).SingleAsync();
        // lab:give if (product.Stock < pieces) return false;
        // lab:give await products.UpdateOneAsync(p => p.Sku == sku, Builders<Product>.Update.Set(p => p.Stock, product.Stock - pieces));
        // lab:give return true;
        var result = await products.UpdateOneAsync(p => p.Sku == sku && p.Stock >= pieces, Builders<Product>.Update.Inc(p => p.Stock, -pieces));
        return result.ModifiedCount == 1;
        // lab:end
    }

    /// <summary>Saves an order. False when the number exists already; then the saved order stays as it is. Every other failure reaches the caller.</summary>
    public static async Task<bool> SaveOnce(IMongoCollection<ShopOrder> orders, ShopOrder order)
    {
        // lab:begin Step 7: insert, and let the server refuse a second one.
        try { await orders.InsertOneAsync(order); return true; }
        catch (MongoWriteException error) when (error.WriteError.Category == ServerErrorCategory.DuplicateKey) { return false; }
        // lab:end
    }
}
