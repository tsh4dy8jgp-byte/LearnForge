using System.Globalization;
using Xunit;

public class PriceTests
{
    public static int Cents(string text) => (int)(decimal.Parse(text, CultureInfo.InvariantCulture) * 100);
    public static bool NeedsManager(int euros) => euros >= 100;

    // lab:begin Step 3: NUnit had [TestCase("4.50", 450)], [TestCase("0.99", 99)] and [TestCase("12", 1200)].
    // lab:give public void Parses(string text, int cents) => Assert.Equal(cents, Cents(text));
    [Theory]
    [InlineData("4.50", 450)]
    [InlineData("0.99", 99)]
    [InlineData("12", 1200)]
    public void Parses(string text, int cents) => Assert.Equal(cents, Cents(text));
    // lab:end

    // lab:begin Step 3: one case just below the limit, one at it and one above it: 99, 100 and 101.
    // lab:give public static TheoryData<int, bool> Limits => throw new NotImplementedException();
    // lab:give public void Needs_a_manager(int euros, bool needed) => Assert.Equal(needed, NeedsManager(euros));
    public static TheoryData<int, bool> Limits => new() { { 99, false }, { 100, true }, { 101, true } };

    [Theory, MemberData(nameof(Limits))]
    public void Needs_a_manager(int euros, bool needed) => Assert.Equal(needed, NeedsManager(euros));
    // lab:end
}
