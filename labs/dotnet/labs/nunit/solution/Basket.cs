using NUnit.Framework;

// lab:begin Step 3: one object for all tests, or one for each?
// lab:give
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
// lab:end
public class BasketTests
{
    private readonly List<string> basket = [];

    [Test, Order(1)]
    public void Adds_one()
    {
        basket.Add("tea");
        Assert.That(basket, Has.Count.EqualTo(1));
    }

    [Test, Order(2)]
    public void Starts_empty() => Assert.That(basket, Is.Empty);
}
