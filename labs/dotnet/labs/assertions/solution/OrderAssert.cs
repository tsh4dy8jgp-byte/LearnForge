using NUnit.Framework;

public record Order(int Id, string State, IReadOnlyList<string> History);

public static class OrderAssert
{
    public static void IsPaid(Order order)
    {
        // lab:begin Step 1: a message that answers the first three questions of the reader.
        if (order.State != "paid") Assert.Fail($"order {order.Id} should be paid, but is {order.State}. Last event: {order.History.LastOrDefault() ?? "none"}");
        // lab:end
    }
}
