using Xunit;

/// <summary>Takes long to start, so once is enough.</summary>
// lab:begin Step 4: xUnit can await the start and the end.
// lab:give public class Server
// lab:give {
// lab:give     public static int Started, Stopped;
// lab:give     public Server() => Started++;
// lab:give     public void Stop() => Stopped++;
// lab:give     public string Get(string path) => path == "/tea" ? "4.50" : "404";
// lab:give }
public class Server : IAsyncLifetime
{
    public static int Started, Stopped;
    private bool ready;

    public async ValueTask InitializeAsync() { await Task.Delay(20); Started++; ready = true; }
    public ValueTask DisposeAsync() { Stopped++; return ValueTask.CompletedTask; }
    public string Get(string path) => !ready ? throw new InvalidOperationException("not started") : path == "/tea" ? "4.50" : "404";
}
// lab:end

// lab:begin Step 4: one server for the three tests.
// lab:give public class CatalogTests
// lab:give {
// lab:give     private readonly Server server = new();
// lab:give
public class CatalogTests(Server server) : IClassFixture<Server>
{
    // lab:end
    [Fact] public void Shows_tea() => Assert.Equal("4.50", server.Get("/tea"));
    [Fact] public void Knows_no_milk() => Assert.Equal("404", server.Get("/milk"));
    [Fact] public void Repeats_itself() => Assert.Equal(server.Get("/tea"), server.Get("/tea"));
}
