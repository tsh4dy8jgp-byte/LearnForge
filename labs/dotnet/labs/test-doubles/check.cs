using Labs.Checks;
using NSubstitute;
using NSubstitute.Exceptions;

public static class Step1
{
    public static void Run()
    {
        var stub = Doubles.StubGoldDiscount();
        Check.Equal(20, stub.PercentFor("gold"), "discount percent for gold", "Doubles.StubGoldDiscount");
        Check.Equal(0, stub.PercentFor("silver"), "unconfigured tier default", "Doubles.StubGoldDiscount");
    }
}

public static class Step2
{
    public static void Run()
    {
        var stub = Doubles.StrictDiscount("gold", 20);
        Check.Equal(20, stub.PercentFor("gold"), "configured exact tier gold", "Doubles.StrictDiscount: configure fallback before specific tier");
        Check.Throws<InvalidOperationException>(
            () => stub.PercentFor("Gold"),
            "case-mismatch tier Gold should fail loudly",
            "Doubles.StrictDiscount: guard Arg.Any<string>() before tier");
        Check.Throws<InvalidOperationException>(
            () => stub.PercentFor("platinum"),
            "unconfigured tier platinum should fail loudly",
            "Doubles.StrictDiscount: guard Arg.Any<string>()");
    }
}

public static class Step3
{
    public static void Run()
    {
        var ok = Substitute.For<IPaymentGateway>();
        ok.Charge("ord-1", 800);
        Doubles.VerifyChargedOnce(ok, "ord-1", 800);

        var none = Substitute.For<IPaymentGateway>();
        Check.Throws<ReceivedCallsException>(
            () => Doubles.VerifyChargedOnce(none, "ord-1", 800),
            "zero charges must fail",
            "Doubles.VerifyChargedOnce: use Received(1)");

        var twice = Substitute.For<IPaymentGateway>();
        twice.Charge("ord-1", 800);
        twice.Charge("ord-1", 800);
        Check.Throws<ReceivedCallsException>(
            () => Doubles.VerifyChargedOnce(twice, "ord-1", 800),
            "duplicate charge must fail",
            "Doubles.VerifyChargedOnce: use Received(1)");

        var wrong = Substitute.For<IPaymentGateway>();
        wrong.Charge("ord-1", 900);
        Check.Throws<ReceivedCallsException>(
            () => Doubles.VerifyChargedOnce(wrong, "ord-1", 800),
            "wrong cents must fail",
            "Doubles.VerifyChargedOnce");
    }
}

public static class Step4
{
    public static void Run()
    {
        var payments = Substitute.For<IPaymentGateway>();
        var captured = Doubles.CaptureCharges(payments);
        payments.Charge("ord-1", 500);
        payments.Charge("ord-2", 750);
        Check.Sequence(
            [new PaymentAttempt("ord-1", 500), new PaymentAttempt("ord-2", 750)],
            captured,
            "captured payment attempts",
            "Doubles.CaptureCharges: capture both orderId and cents in call order");
    }
}

public static class Step5
{
    public static void Run()
    {
        var feed = Doubles.TransientThenRate(110);
        Check.Throws<TimeoutException>(
            () => feed.RateFor("EUR"),
            "first call throws TimeoutException",
            "Doubles.TransientThenRate: first callback throws TimeoutException");
        Check.Equal(110, feed.RateFor("EUR"), "second call returns rate", "Doubles.TransientThenRate");
        Check.Equal(110, feed.RateFor("EUR"), "subsequent calls stay at rate", "Doubles.TransientThenRate");
    }
}

public static class Step6
{
    private sealed class RefactoredCheckout(IDiscountLookup discounts, IPaymentGateway payments) : ICheckout
    {
        public void Pay(string orderId, string tier, int cents)
        {
            var normalized = char.ToUpperInvariant(tier[0]) + tier[1..];
            _ = discounts.PercentFor(normalized);
            var percent = discounts.PercentFor(normalized);
            payments.Charge(orderId, cents - (cents * percent / 100));
        }
    }

    private sealed class NoDiscountBugCheckout(IDiscountLookup discounts, IPaymentGateway payments) : ICheckout
    {
        public void Pay(string orderId, string tier, int cents)
        {
            _ = discounts.PercentFor(tier);
            payments.Charge(orderId, cents);
        }
    }

    private sealed class DoubleDiscountBugCheckout(IDiscountLookup discounts, IPaymentGateway payments) : ICheckout
    {
        public void Pay(string orderId, string tier, int cents)
        {
            var percent = discounts.PercentFor(tier);
            payments.Charge(orderId, cents - (2 * cents * percent / 100));
        }
    }

    private sealed class WrongOrderIdBugCheckout(IDiscountLookup discounts, IPaymentGateway payments) : ICheckout
    {
        public void Pay(string orderId, string tier, int cents)
        {
            var percent = discounts.PercentFor(tier);
            payments.Charge("wrong", cents - (cents * percent / 100));
        }
    }

    public static void Run()
    {
        CheckoutVerifier.VerifyGoldOrder((d, p) => new StandardCheckout(d, p));

        try
        {
            CheckoutVerifier.VerifyGoldOrder((d, p) => new RefactoredCheckout(d, p));
        }
        catch (Exception error)
        {
            Check.Fail("valid refactored checkout passes", error.Message, "FakeCheckoutTest: tolerate casing and repeated reads");
        }

        Check.Throws<InvalidOperationException>(
            () => CheckoutVerifier.VerifyGoldOrder((d, p) => new NoDiscountBugCheckout(d, p)),
            "missing-discount bug must be caught",
            "CheckoutVerifier.VerifyGoldOrder: assert final charged cents is 800");

        Check.Throws<InvalidOperationException>(
            () => CheckoutVerifier.VerifyGoldOrder((d, p) => new DoubleDiscountBugCheckout(d, p)),
            "double-discount bug must be caught",
            "CheckoutVerifier.VerifyGoldOrder: assert final charged cents is 800");

        Check.Throws<InvalidOperationException>(
            () => CheckoutVerifier.VerifyGoldOrder((d, p) => new WrongOrderIdBugCheckout(d, p)),
            "wrong-order-id bug must be caught",
            "CheckoutVerifier.VerifyGoldOrder: assert charged orderId");
    }
}
