using System.Globalization;
using NUnit.Framework;

public class Prices
{
    public static int Cents(string text) => (int)(decimal.Parse(text, CultureInfo.InvariantCulture) * 100);

    public static IEnumerable<TestCaseData> Cases()
    {
        // lab:begin Step 1: three cases, each with a name.
        yield return new TestCaseData("4.50", 450).SetName("price 4.50");
        yield return new TestCaseData("0.99", 99).SetName("price 0.99");
        yield return new TestCaseData("12", 1200).SetName("price 12");
        // lab:end
    }

    // lab:begin Step 1: connect the test with the cases.
    // lab:give [Test, Explicit("needs its cases")]
    [TestCaseSource(nameof(Cases))]
    // lab:end
    public void Parses(string text, int cents) => Assert.That(Cents(text), Is.EqualTo(cents));
}
