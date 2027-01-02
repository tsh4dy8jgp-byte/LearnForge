// lab:begin Step 7: your tests for Discount.Percent, in NUnit or xUnit.
// lab:give
using NUnit.Framework;

public class BetterTests
{
    [TestCase(9_999, true, 0)]
    [TestCase(10_000, true, 5)]
    [TestCase(19_999, true, 5)]
    [TestCase(20_000, true, 10)]
    [TestCase(50_000, false, 0)]
    public void Gives(int total, bool member, int percent) => Assert.That(Discount.Percent(total, member), Is.EqualTo(percent));
}
// lab:end
