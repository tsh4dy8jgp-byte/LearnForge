public interface IDiscountLookup
{
    int PercentFor(string tier);
}

public interface IPaymentGateway
{
    void Charge(string orderId, int cents);
}

public interface IRateFeed
{
    int RateFor(string currency);
}

public sealed record PaymentAttempt(string OrderId, int Cents);

public interface ICheckout
{
    void Pay(string orderId, string tier, int cents);
}

public sealed class StandardCheckout(IDiscountLookup discounts, IPaymentGateway payments) : ICheckout
{
    public void Pay(string orderId, string tier, int cents)
    {
        var percent = discounts.PercentFor(tier);
        var finalCents = cents - (cents * percent / 100);
        payments.Charge(orderId, finalCents);
    }
}
