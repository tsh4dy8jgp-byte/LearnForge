/// <summary>The price of a delivery in cents. You do not have to change this file.</summary>
public static class Delivery
{
    /// <summary>490 cents. Free from a total of 50.00 on. Express is 990, whatever the total is. A negative total is an ArgumentOutOfRangeException.</summary>
    public static int Cents(int total, bool express)
    {
        if (total < 0) throw new ArgumentOutOfRangeException(nameof(total));
        return express ? 990 : total >= 5000 ? 0 : 490;
    }
}
