using MongoDB.Bson.Serialization.Attributes;

public sealed class Line
{
    public string Sku { get; set; } = "";
    public int Quantity { get; set; }
}

// lab:begin Step 3: old orders have no Currency, and new ones have fields that we do not know. Both must be readable.
// lab:give public sealed class ShopOrder
// lab:give {
// lab:give     [BsonId]
// lab:give     public string Number { get; set; } = "";
// lab:give     public string State { get; set; } = "open";
// lab:give     public decimal Total { get; set; }
// lab:give     public string? Currency { get; set; }
// lab:give     public DateTime Created { get; set; }
// lab:give     public List<Line> Lines { get; set; } = [];
// lab:give }
/// <summary>An order as the shop stores it. Without a currency it is in EUR.</summary>
[BsonIgnoreExtraElements]
public sealed class ShopOrder
{
    [BsonId]
    public string Number { get; set; } = "";
    public string State { get; set; } = "open";
    public decimal Total { get; set; }
    public string Currency { get; set; } = "EUR";
    public DateTime Created { get; set; }
    public List<Line> Lines { get; set; } = [];
}
// lab:end

public sealed class Product
{
    [BsonId]
    public string Sku { get; set; } = "";
    public int Stock { get; set; }
}
