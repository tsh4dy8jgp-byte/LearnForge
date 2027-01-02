/// <summary>
/// Challenge: replace brittle interaction mocks with clean in-memory fakes.
/// - FakeDiscountLookup looks up tiers case-insensitively (default 0 when missing).
/// - FakePaymentGateway records every Charge call in Charges.
/// - CheckoutVerifier.VerifyGoldOrder builds fakes with "gold" -> 20, runs Pay("ord-1", "gold", 1000),
///   and verifies exactly one charge ("ord-1", 800) without constraining internal call counts or tier casing.
/// </summary>
public sealed class FakeDiscountLookup(Dictionary<string, int> rates) : IDiscountLookup
{
    // lab:begin Challenge: implement a case-insensitive in-memory IDiscountLookup fake.
    // lab:give public int PercentFor(string tier) => throw new NotImplementedException();
    private readonly Dictionary<string, int> map = new(rates, StringComparer.OrdinalIgnoreCase);

    public int PercentFor(string tier) => map.GetValueOrDefault(tier, 0);
    // lab:end
}

public sealed class FakePaymentGateway : IPaymentGateway
{
    // lab:begin Challenge: implement an in-memory IPaymentGateway fake recording Charges.
    // lab:give public List<PaymentAttempt> Charges { get; } = [];
    // lab:give public void Charge(string orderId, int cents) => throw new NotImplementedException();
    public List<PaymentAttempt> Charges { get; } = [];

    public void Charge(string orderId, int cents) => Charges.Add(new PaymentAttempt(orderId, cents));
    // lab:end
}

public static class CheckoutVerifier
{
    /// <summary>Throws InvalidOperationException if the checkout does not charge ("ord-1", 800) exactly once.</summary>
    public static void VerifyGoldOrder(Func<IDiscountLookup, IPaymentGateway, ICheckout> factory)
    {
        // lab:begin Challenge: run checkout with fakes and assert the observable charge outcome only.
        var discounts = new FakeDiscountLookup(new Dictionary<string, int> { ["gold"] = 20 });
        var payments = new FakePaymentGateway();
        var checkout = factory(discounts, payments);

        checkout.Pay("ord-1", "gold", 1000);

        if (payments.Charges.Count != 1)
            throw new InvalidOperationException($"Expected 1 charge, got {payments.Charges.Count}");

        var charge = payments.Charges[0];
        if (charge.OrderId != "ord-1" || charge.Cents != 800)
            throw new InvalidOperationException($"Unexpected charge: ({charge.OrderId}, {charge.Cents})");
        // lab:end
    }
}
