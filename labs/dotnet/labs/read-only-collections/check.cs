using System.Collections.Frozen;
using System.Collections.Immutable;
using Labs.Checks;

public static class Step1
{
    public static void Run()
    {
        var report = new RunReport();
        var results = report.Results;
        report.Add("login");
        Check.Sequence(["login"], results, "a view that was taken before the first result", "Results: a view, not a copy");
        Check.That(results is not List<string>, "nobody can cast Results to List<string>", "the cast works, and the caller can call Clear", "Results: what object do you hand out?");
        if (results is IList<string> list)
            Check.Throws<NotSupportedException>(() => list.Add("fake"), "Add through IList<string>", "Results");
    }
}

public static class Step2
{
    public static void Run()
    {
        var report = new RunReport();
        report.Add("login");
        var snapshot = report.Snapshot();
        report.Add("search");
        Check.Sequence(["login"], snapshot, "the snapshot after another result", "Snapshot: AsReadOnly on the list itself is only a view");
    }
}

public static class Step3
{
    public static void Run()
    {
        var tags = new List<string> { "smoke" };
        var suite = new Suite("web", tags);
        tags.Add("slow");
        Check.Sequence(["smoke"], suite.Tags, "the tags after the caller changed its list", "Suite: copy what you keep");
        Check.Sequence(["a", "b"], new Suite("api", new[] { "b", "a" }.Order()).Tags, "the tags from a LINQ query", "Suite: the parameter can be any sequence");
    }
}

public static class Step4
{
    public static void Run()
    {
        var json = Headers.Empty.With("Accept", "application/json");
        var xml = json.With("accept", "text/xml").With("X-Trace", "1");
        Check.Equal(("application/json", 1), (json["Accept"], json.Count), "the first headers after With was called on them", "With: does it change this object?");
        Check.Equal(("text/xml", 2), (xml["ACCEPT"], xml.Count), "the new headers, where a header was replaced and one added", "With: Add refuses a name that exists, and Add, SetItem and Remove all return the new dictionary");
        Check.Equal(0, Headers.Empty.Count, "the number of headers in Empty", "With");
    }
}

public static class Step5
{
    public static void Run()
    {
        object roles = TestData.Roles;
        if (roles is string[] array)
        {
            array[0] = "hacker";
            Check.Fail("no test can change the shared roles", $"Roles[0] = \"hacker\" works, and now every test sees {Check.Show(TestData.Roles)}", "Roles: the type of the field");
        }
        if (roles is IList<string> list)
            Check.Throws<NotSupportedException>(() => list[0] = "hacker", "changing a role through IList<string>", "Roles");
        Check.Sequence(["customer", "editor", "admin"], (IEnumerable<string>)roles, "the roles", "Roles");
    }
}

public static class Step6
{
    public static void Run()
    {
        Check.Equal(2, TestData.Count(["a", "b"]), "the number of two roles", "Count");
        Check.Equal(0, TestData.Count([]), "the number of no roles", "Count");
        Check.Equal(0, TestData.Count(default), "the number for an array that was never set", "Count: IsDefault");
    }
}

public static class Step7
{
    public static void Run()
    {
        var prices = TestData.Prices([("tea", 4.5m), ("cup", 8)]);
        Check.Equal((4.5m, 8m, 2), (prices["tea"], prices["cup"], prices.Count), "two prices and the number of products", "Prices");
        Check.That(prices is FrozenDictionary<string, decimal>, "a collection that is optimized for reading", prices.GetType().Name, "Prices: System.Collections.Frozen");
        Check.Throws<ArgumentException>(() => TestData.Prices([("tea", 1), ("tea", 2)]), "a code that occurs twice", "Prices: one way to build the dictionary keeps the last one without telling you");
    }
}

public static class Step8
{
    public static void Run()
    {
        var source = new List<string> { "b", "a", "b" };
        var first = TestPlan.Create(source);
        source.Clear();
        Check.Sequence(["b", "a"], first, "a plan from b, a, b after the source was cleared", "Create");
        var second = first.Add("c").Remove("b");
        Check.Sequence(["b", "a"], first, "the first plan after Add and Remove", "Add and Remove: the old plan never changes");
        Check.Sequence(["a", "c"], second, "the new plan", "Add and Remove");
        Check.That(ReferenceEquals(first, first.Add("a")) && ReferenceEquals(first, first.Remove("x")), "the same object when nothing changes", "a new object", "Add and Remove: names that are already there, or not there");
        var (added, removed) = first.Changes(first.Add("z").Add("d").Remove("b"));
        Check.Sequence(["z", "d"], added, "the added names", "Changes: the order of the new plan");
        Check.Sequence(["b"], removed, "the removed names", "Changes");
        Check.Equal((0, "a"), (TestPlan.Empty.Count, second[0]), "the size of Empty, and the first test of the new plan", "Empty and the indexer");
        Check.Equal(0, TestPlan.Empty.Count + (TestPlan.Empty.Add("x").Count - 1), "Empty after something was added to it", "Empty is shared by everybody");
    }
}

public static class Step9
{
    public static void Run()
    {
        var source = new List<string?> { "admin", "guest", null, "admin" };
        var rest = Memory.Without(source, "admin");
        source.Add("late");
        Check.Sequence(["guest", null], rest, "the rest, after the source has changed", "Without: a copy, and not a view or a query");
        Check.Sequence([1, 3], Memory.Without([1, 2, 3], 2), "the rest of a list of numbers", "Without: the type must stay open");
        Check.That((object)rest is not (List<string> or string[]), "a list that no cast can open", $"a {rest.GetType().Name}", "Without: a caller can cast this and change it");
    }
}
