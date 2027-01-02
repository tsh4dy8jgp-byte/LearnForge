// This file is correct. Write tests for it; you do not need to change it.

public static class Voucher
{
    /// <summary>
    /// SAVE10 takes 10 % off totals from 50.00 on, but at most 20.00. Any other code gives 0.
    /// A negative total is an ArgumentOutOfRangeException.
    /// </summary>
    public static decimal Discount(decimal total, string code)
    {
        if (total < 0) throw new ArgumentOutOfRangeException(nameof(total));
        if (code != "SAVE10") return 0;
        if (total < 50) return 0;
        return Math.Min(total * 0.10m, 20);
    }
}

public sealed class Basket
{
    private readonly List<(string Name, decimal Price, int Quantity)> items = [];

    /// <summary>The names in the order in which they were added, each once.</summary>
    public IReadOnlyList<string> Names => items.Select(i => i.Name).ToArray();

    public decimal Total => items.Sum(i => i.Price * i.Quantity);

    /// <summary>Adding a name again raises its quantity.</summary>
    public void Add(string name, decimal price, int quantity = 1)
    {
        var index = items.FindIndex(i => i.Name == name);
        if (index < 0) items.Add((name, price, quantity));
        else items[index] = (name, price, items[index].Quantity + quantity);
    }

    public void Remove(string name) => items.RemoveAll(i => i.Name == name);
}
