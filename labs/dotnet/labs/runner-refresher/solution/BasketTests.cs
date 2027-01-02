using NUnit.Framework;

public class BasketTests
{
    // lab:begin Steps 4 and 5: create a new Basket in [SetUp], then test Total, Add, Remove and Names.
    // lab:give
    private Basket basket = null!;

    [SetUp]
    public void A_basket_with_tea_and_two_cups()
    {
        basket = new Basket();
        basket.Add("tea", 4.50m);
        basket.Add("cup", 8, quantity: 2);
    }

    [Test]
    public void Total_multiplies_by_quantity() => Assert.That(basket.Total, Is.EqualTo(20.50m));

    [Test]
    public void Adding_again_raises_the_quantity()
    {
        basket.Add("tea", 4.50m);
        Assert.That(basket.Total, Is.EqualTo(25.00m));
    }

    [Test]
    public void Remove_takes_out_one_name()
    {
        basket.Remove("cup");
        Assert.That(basket.Total, Is.EqualTo(4.50m));
    }

    [Test]
    public void Names_keep_their_order_and_appear_once()
    {
        basket.Add("tea", 4.50m);
        basket.Add("bag", 1);
        Assert.That(basket.Names, Is.EqualTo(new[] { "tea", "cup", "bag" }));
    }
    // lab:end
}
