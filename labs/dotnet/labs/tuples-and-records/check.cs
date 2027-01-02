using Labs.Checks;

public static class Step1
{
    public static void Run()
    {
        var count = Matrix.Count([true, false, true]);
        Check.Equal(2, count.Passed, "Passed for two passes and one failure", "Count");
        Check.Equal(1, count.Failed, "Failed for two passes and one failure", "Count");
    }
}

public static class Step2
{
    public static void Run()
    {
        var slowest = Matrix.Slowest([("chrome", "linux", 5), ("firefox", "linux", 9), ("chrome", "linux", 7), ("chrome", "linux", 6), ("chrome", "windows", 1)]);
        Check.Equal(3, slowest.Count, "the number of pairs", "Slowest: the key has two parts");
        Check.Equal(7, slowest[("chrome", "linux")], "the slowest run of chrome on linux", "Slowest: 5, then 7, then 6");
        Check.Equal(9, slowest[("firefox", "linux")], "the slowest run of firefox on linux", "Slowest");
    }
}

public static class Step3
{
    public static void Run()
    {
        var ana = new TestUser("ana", "customer");
        Check.Equal("NL", ana.Country, "the country when a test does not name one", "TestUser: the default value");
        Check.That(ana.Equals(new TestUser("ana", "customer", "NL")), "two users with the same values are equal", "they are not", "TestUser: which kind of type compares by value?");
        Check.That(!ana.Equals(new TestUser("ana", "customer", "BE")), "users from two countries are different", "they are equal", "TestUser");
        var writable = typeof(TestUser).GetProperties().FirstOrDefault(p => p.SetMethod is { IsPublic: true } set && !set.ReturnParameter.GetRequiredCustomModifiers().Any(m => m.Name == "IsExternalInit"));
        Check.That(writable is null, "properties that nobody can change later", $"{writable?.Name} has a public set", "TestUser: a positional record writes the properties for you");
    }
}

public static class Step4
{
    public static void Run()
    {
        var admin = Users.Admin("eva");
        Check.Equal("TestUser { Name = eva, Role = admin, Country = NL }", admin.ToString(), "the administrator", "Admin: copy Default, and change two values");
        Check.Equal("TestUser { Name = ana, Role = customer, Country = NL }", Users.Default.ToString(), "the default user afterwards", "Admin: other tests use Default too");
    }
}

public static class Step5
{
    public static void Run()
    {
        var secret = new Credentials("ana", "tulip-42");
        Check.Equal("Credentials { User = ana, Password = *** }", secret.ToString(), "the text of the credentials", "Credentials: PrintMembers writes what stands between the braces");
        Check.That(!secret.Equals(new Credentials("ana", "other")), "credentials with two passwords are different", "they are equal", "Credentials: change the text, not the equality");
    }
}

public static class Step6
{
    public static void Run()
    {
        var order = new Order(5, ["tea", "cup"]);
        Check.That(order.Equals(new Order(5, new List<string> { "tea", "cup" })), "orders with equal lines are equal", "they are not", "Order.Equals: a list compares by reference");
        Check.That(order == new Order(5, ["tea", "cup"]), "== agrees with Equals", "it does not", "Order.Equals");
        Check.That(order != new Order(5, ["cup", "tea"]), "the order of the lines matters", "it does not", "Order.Equals");
        Check.That(order != new Order(6, ["tea", "cup"]), "the number matters", "it does not", "Order.Equals");
        Check.That(!order.Equals(null), "an order is not equal to null", "it is", "Order.Equals");
        Check.Equal(order.GetHashCode(), new Order(5, ["tea", "cup"]).GetHashCode(), "the hash code of an equal order", "Order.GetHashCode: change it together with Equals");
    }
}

public static class Step8
{
    public static void Run()
    {
        var expected = new Expectation(200, "application/json", 10.00m, "EUR");
        static string Show(IEnumerable<Difference> all) => string.Join(", ", all.Select(d => $"{d.Field} {Check.Show(d.Expected)} {Check.Show(d.Actual)}"));
        Check.Equal("", Show(Comparison.Differences(expected, expected)), "the differences between equal objects", "Differences");
        Check.Equal("Status 200 500, Total 10.00 9, Currency \"EUR\" null", Show(Comparison.Differences(expected, new(500, "application/json", 9, null))), "the differences of a bad answer", "Differences: every field, in the order of the declaration");
        Check.Equal("", Show(Comparison.Differences(expected, expected with { ContentType = "Application/JSON ; charset=utf-8" })), "the differences between two spellings of one content type", "Differences: ContentType");
        Check.Equal("ContentType \"application/json\" \"text/html; charset=utf-8\"", Show(Comparison.Differences(expected, expected with { ContentType = "text/html; charset=utf-8" })), "the difference between two content types", "Differences: show the original values");
        Check.Equal("", Show(Comparison.Differences(expected, expected with { Total = 10.01m }, 0.01m)), "the differences with a total that is 0.01 off and a tolerance of 0.01", "Differences: at most the tolerance");
        Check.Equal("Total 10.00 9.98", Show(Comparison.Differences(expected, expected with { Total = 9.98m }, 0.01m)), "the differences with a total that is 0.02 too low", "Differences: a total can also be too low");
        Check.Equal("Status 200 404", Show(Comparison.Differences(expected, new(404, "application/json", 1, null), 0, "Total", "Currency")), "the differences when Total and Currency are ignored", "Differences: ignore");
        Check.Throws<ArgumentException>(() => Comparison.Differences(expected, expected, 0, "total"), "ignoring the unknown field \"total\"", "Differences: a typo in ignore");
        Check.Throws<ArgumentOutOfRangeException>(() => Comparison.Differences(expected, expected, -1), "a negative tolerance", "Differences: tolerance");
    }
}

public static class Step7
{
    public static void Run()
    {
        Check.Equal(false, new RunClass("pay", 1.5).Equals(new RunClass("pay", 1.5)), "RunClass: equality of two objects with equal values", "RunClass: it has an identity");
        Check.Equal(true, new RunRecord("pay", 1.5).Equals(new RunRecord("pay", 1.5)), "RunRecord: equality of two objects with equal values", "RunRecord");
        Check.Equal(true, new RunValue("pay", 1.5).Equals(new RunValue("pay", 1.5)), "RunValue: equality of two objects with equal values", "RunValue");
        Check.Equal(false, typeof(RunClass).IsValueType, "RunClass: whether an assignment copies", "RunClass");
        Check.Equal(false, typeof(RunRecord).IsValueType, "RunRecord: whether an assignment copies", "RunRecord: an assignment must share the object");
        Check.Equal(true, typeof(RunValue).IsValueType, "RunValue: whether an assignment copies", "RunValue: a record alone is a class");
        var baseline = new RunRecord("pay", 1.5);
        var alias = baseline;
        Check.That(ReferenceEquals(baseline, alias), "shared identity after assignment", "distinct objects", "RunRecord");
        Check.Equal(false, baseline.Equals(new RunRecord("pay", 2)), "different durations compare unequal", "RunRecord: include Seconds in equality");
        Check.Equal(false, new RunValue("pay", 1.5).Equals(new RunValue("cart", 1.5)), "different names compare unequal", "RunValue: include Name in equality");
        foreach (var type in new[] { typeof(RunClass), typeof(RunRecord), typeof(RunValue) })
            foreach (var property in type.GetProperties())
                Check.That(property.SetMethod is not { IsPublic: true } set || set.ReturnParameter.GetRequiredCustomModifiers().Length > 0, $"{type.Name}.{property.Name} without a public set", "it can be set from outside", type.Name);
        Check.Equal(("pay", 1.5, "pay", 1.5), (new RunClass("pay", 1.5).Name, new RunClass("pay", 1.5).Seconds, new RunValue("pay", 1.5).Name, new RunValue("pay", 1.5).Seconds), "the values", "the constructors");
    }
}

public static class Step9
{
    public static void Run()
    {
        var answer = Memory.Extremes([new("login", 120), new("pay", 900), new("cart", 80)]);
        Check.Equal(("cart", 80), (answer.Fastest.Test, answer.Fastest.Ms), "the fastest of three runs", "Extremes");
        Check.Equal(("pay", 900), (answer.Slowest.Test, answer.Slowest.Ms), "the slowest of three runs", "Extremes");
        Check.Throws<ArgumentException>(() => Memory.Extremes([]), "no runs", "Extremes");
    }
}
