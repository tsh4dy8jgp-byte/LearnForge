using System.Globalization;
using System.Runtime.CompilerServices;

public sealed class PriceException(string message) : Exception(message);

/// <summary>
/// Equal(4400, total + delivery) compares two amounts in cents. When they differ, it throws a PriceException with a message such as:
///   total + delivery is 44.90, expected 44.00 (+90 cents)
/// The text in front is what the caller has written as the second argument. Amounts always have a point, on every computer.
/// </summary>
public static class PriceAssert
{
    // lab:begin Step 2: the caller passes two arguments only.
    // lab:give public static void Equal(int expected, int actual) => throw new NotImplementedException();
    public static void Equal(int expected, int actual, [CallerArgumentExpression(nameof(actual))] string? text = null)
    {
        if (expected != actual) throw new PriceException(string.Create(CultureInfo.InvariantCulture, $"{text} is {actual / 100m:0.00}, expected {expected / 100m:0.00} ({actual - expected:+0;-0} cents)"));
    }
    // lab:end
}
