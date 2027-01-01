public static class Discount
{
    /// <summary>The discount in percent for a total in cents. Guests get nothing. Members get 5 percent from 100.00 on, and 10 percent from 200.00 on.</summary>
    public static int Percent(int total, bool member) => !member ? 0 : total >= 20_000 ? 10 : total >= 10_000 ? 5 : 0;
}
