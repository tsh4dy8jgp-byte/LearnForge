using Xunit;

public static class Product
{
    public static bool Broken;      // the check uses this to see whether your tests still find a fault
    public static string Load(string file) => throw (Broken ? new InvalidOperationException("oops") : new FileNotFoundException(file));
    public static string[] Tags() => Broken ? ["new", "old"] : ["sale", "new"];
    public static double Total() => 0.1 + 0.2 + (Broken ? 0.05 : 0);
}

public class WordTests
{
    // NUnit: Assert.Catch<IOException>(() => Product.Load("x"));   Any exception that derives from IOException is fine.
    [Fact]
    public void Reads_a_missing_file()
    {
        // lab:begin Step 6: FileNotFoundException derives from IOException.
        // lab:give Assert.Throws<IOException>(() => { Product.Load("x"); });
        Assert.ThrowsAny<IOException>(() => { Product.Load("x"); });
        // lab:end
    }

    // NUnit: Assert.That(Product.Tags(), Is.EquivalentTo(new[] { "new", "sale" }));   In any order.
    [Fact]
    public void Shows_the_tags()
    {
        // lab:begin Step 6: the order does not matter.
        // lab:give Assert.Equal(["new", "sale"], Product.Tags());
        Assert.Equivalent(new[] { "new", "sale" }, Product.Tags(), strict: true);
        // lab:end
    }

    // NUnit: Assert.That(Product.Total(), Is.EqualTo(0.3).Within(0.01));
    [Fact]
    public void Adds_up()
    {
        // lab:begin Step 6: 0.1 + 0.2 is not exactly 0.3.
        // lab:give Assert.Equal(0.3, Product.Total());
        Assert.Equal(0.3, Product.Total(), tolerance: 0.01);
        // lab:end
    }
}
