using NUnit.Framework;

public class VoucherTests
{
    // lab:begin Step 1: a [Test] for an ordinary discount.
    // lab:give
    [Test]
    public void Save10_takes_ten_percent_off() =>
        Assert.That(Voucher.Discount(100, "SAVE10"), Is.EqualTo(10));
    // lab:end

    // lab:begin Step 2: one test with several [TestCase] lines for the limits and for an unknown code.
    // lab:give
    [TestCase(49.99, "SAVE10", 0)]
    [TestCase(50.00, "SAVE10", 5)]
    [TestCase(200.00, "SAVE10", 20)]
    [TestCase(300.00, "SAVE10", 20)]
    [TestCase(100.00, "OTHER", 0)]
    [TestCase(0, "SAVE10", 0)]
    public void Discount_depends_on_total_and_code(decimal total, string code, decimal expected) =>
        Assert.That(Voucher.Discount(total, code), Is.EqualTo(expected));
    // lab:end

    // lab:begin Step 3: a test that expects the exception for a negative total.
    // lab:give
    [Test]
    public void A_negative_total_is_refused()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => Voucher.Discount(-0.01m, "OTHER"));
        Assert.That(error!.ParamName, Is.EqualTo("total"));
    }
    // lab:end
}
