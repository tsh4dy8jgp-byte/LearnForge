// lab:begin Step 1: your tests, in NUnit or xUnit. Use only the public method of Delivery.
// lab:give
using NUnit.Framework;

public class DeliveryTests
{
    [TestCase(4999, false, 490)]
    [TestCase(5000, false, 0)]
    [TestCase(0, false, 490)]
    [TestCase(4999, true, 990)]
    [TestCase(9000, true, 990)]
    public void Costs(int total, bool express, int cents) => Assert.That(Delivery.Cents(total, express), Is.EqualTo(cents));

    [Test]
    public void Refuses_a_negative_total() => Assert.Throws<ArgumentOutOfRangeException>(() => Delivery.Cents(-1, false));
}
// lab:end
