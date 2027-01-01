using NUnit.Framework;

public record Receipt(string Shop, int Total, string Currency);

public class ReceiptTests
{
    private readonly Receipt receipt = new("Tea & Co", 540, "USD");     // everything is wrong here

    [Test]
    public void Shows_the_right_values()
    {
        // lab:begin Step 5: see all wrong fields in one run.
        // lab:give Assert.That(receipt.Shop, Is.EqualTo("Tea and Co"), "shop");
        // lab:give Assert.That(receipt.Total, Is.EqualTo(450), "total");
        // lab:give Assert.That(receipt.Currency, Is.EqualTo("EUR"), "currency");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(receipt.Shop, Is.EqualTo("Tea and Co"), "shop");
            Assert.That(receipt.Total, Is.EqualTo(450), "total");
            Assert.That(receipt.Currency, Is.EqualTo("EUR"), "currency");
        }
        // lab:end
    }
}
