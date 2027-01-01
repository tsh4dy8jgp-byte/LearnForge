using Xunit;

public static class Users
{
    public static readonly List<string> All = [];
    public static int Created;
    public static string Create() { Created++; var name = $"user{Created}"; lock (All) All.Add(name); return name; }
    public static void Remove(string name) { lock (All) All.Remove(name); }
}

// lab:begin Step 1: NUnit called Create before each test, and Remove after it. Who does it now?
// lab:give public class UserTests
// lab:give {
// lab:give     private string user = "";
// lab:give
// lab:give     // [SetUp]
// lab:give     private void BeforeEach() => user = Users.Create();
// lab:give
// lab:give     // [TearDown]
// lab:give     private void AfterEach() => Users.Remove(user);
public class UserTests : IDisposable
{
    private readonly string user = Users.Create();

    public void Dispose() => Users.Remove(user);
    // lab:end

    [Fact] public void Can_sign_in() => Assert.Contains(user, Users.All);
    [Fact] public void Has_a_name() => Assert.StartsWith("user", user);
}
