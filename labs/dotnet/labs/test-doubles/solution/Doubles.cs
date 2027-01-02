using NSubstitute;

public static class Doubles
{
    /// <summary>Returns an IDiscountLookup substitute configured so PercentFor("gold") returns 20.</summary>
    public static IDiscountLookup StubGoldDiscount()
    {
        // lab:begin Step 1: create an NSubstitute double for IDiscountLookup and stub "gold" -> 20.
        var discounts = Substitute.For<IDiscountLookup>();
        discounts.PercentFor("gold").Returns(20);
        return discounts;
        // lab:end
    }

    /// <summary>
    /// Returns an IDiscountLookup substitute that returns percent for the exact tier (case-sensitive),
    /// and throws InvalidOperationException for any unconfigured or mismatched call (such as "Gold" vs "gold").
    /// </summary>
    public static IDiscountLookup StrictDiscount(string tier, int percent)
    {
        // lab:begin Step 2: fail loudly on unconfigured/mismatched calls instead of silently returning default 0.
        var discounts = Substitute.For<IDiscountLookup>();
        discounts.PercentFor(Arg.Any<string>()).Returns(call =>
            string.Equals(call.Arg<string>(), tier, StringComparison.Ordinal)
                ? percent
                : throw new InvalidOperationException($"Unconfigured tier: {call.Arg<string>()}"));
        return discounts;
        // lab:end
    }

    /// <summary>Verifies that payments.Charge(orderId, cents) was called exactly once.</summary>
    public static void VerifyChargedOnce(IPaymentGateway payments, string orderId, int cents)
    {
        // lab:begin Step 3: assert Charge was received exactly once with the expected arguments.
        payments.Received(1).Charge(orderId, cents);
        // lab:end
    }

    /// <summary>Attaches a callback to payments so every Charge call is recorded into the returned list in order.</summary>
    public static List<PaymentAttempt> CaptureCharges(IPaymentGateway payments)
    {
        // lab:begin Step 4: capture each Charge(orderId, cents) call into captured and return the list.
        var captured = new List<PaymentAttempt>();
        payments.When(p => p.Charge(Arg.Any<string>(), Arg.Any<int>()))
            .Do(call => captured.Add(new PaymentAttempt(call.ArgAt<string>(0), call.ArgAt<int>(1))));
        return captured;
        // lab:end
    }

    /// <summary>Returns an IRateFeed substitute whose first RateFor("EUR") call throws TimeoutException and subsequent calls return rate.</summary>
    public static IRateFeed TransientThenRate(int rate)
    {
        // lab:begin Step 5: simulate a transient TimeoutException on the first call, then succeed with rate.
        var feed = Substitute.For<IRateFeed>();
        feed.RateFor("EUR").Returns(_ => throw new TimeoutException("transient"), _ => rate);
        return feed;
        // lab:end
    }
}
