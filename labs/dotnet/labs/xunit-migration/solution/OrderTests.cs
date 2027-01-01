using Xunit;

public class OrderShop
{
    private readonly Dictionary<int, string> orders = [];
    public int Create(string item) { orders[orders.Count + 1] = "open"; return orders.Count; }
    public void Pay(int id) => orders[id] = orders.ContainsKey(id) ? "paid" : throw new KeyNotFoundException($"no order {id}");
    public string State(int id) => orders[id];
}

public class OrderTests
{
    private readonly OrderShop shop = new();
    // lab:begin Step 2: NUnit kept this field from one test to the next. xUnit does not.
    // lab:give private int id;
    // lab:give
    // lab:give [Fact] public void Creates() { id = shop.Create("tea"); Assert.Equal("open", shop.State(id)); }
    // lab:give
    // lab:give [Fact] public void Pays() { shop.Pay(id); Assert.Equal("paid", shop.State(id)); }

    [Fact]
    public void Creates()
    {
        var id = shop.Create("tea");
        Assert.Equal("open", shop.State(id));
    }

    [Fact]
    public void Pays()
    {
        var id = shop.Create("cup");
        shop.Pay(id);
        Assert.Equal("paid", shop.State(id));
    }
    // lab:end
}
