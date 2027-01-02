using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using WireMock.Settings;

/// <summary>
/// One stub server for a whole suite. Each test sets its stubs, and calls EndTest at its end.
/// - Address is where the product sends its requests.
/// - Stub(method, path, status, body) adds an answer for the running test.
/// - EndTest(failed) removes all stubs and the log, so the next test starts clean. It does so in every case.
/// - Then it throws an InvalidOperationException with one line for each problem: "no stub: GET /x" for a request that no stub has answered,
///   and "never called: POST /mails" for a stub that nobody has used.
/// - With failed = true it throws nothing, because a second exception would hide the first failure.
/// </summary>
public sealed class StubbedShop : IDisposable
{
    // lab:begin Challenge: fulfil the contract above.
    // lab:give public Uri Address => throw new NotImplementedException();
    // lab:give public void Stub(string method, string path, int status, string body) => throw new NotImplementedException();
    // lab:give public void EndTest(bool failed) => throw new NotImplementedException();
    // lab:give public void Dispose() { }
    private readonly WireMockServer server = WireMockServer.Start(new WireMockServerSettings { Urls = ["http://127.0.0.1:0"] });
    private readonly List<string> stubs = [];

    public Uri Address => new(server.Url!);

    public void Stub(string method, string path, int status, string body)
    {
        stubs.Add($"{method} {path}");
        server.Given(Request.Create().WithPath(path).UsingMethod(method)).RespondWith(Response.Create().WithStatusCode(status).WithBody(body));
    }

    public void EndTest(bool failed)
    {
        var log = server.LogEntries.Select(e => (Text: $"{e.RequestMessage!.Method} {e.RequestMessage.Path}", Fits: e.RequestMatchResult?.IsPerfectMatch == true)).ToArray();
        var unused = stubs.Except(log.Where(l => l.Fits).Select(l => l.Text)).ToList();
        var problems = log.Where(l => !l.Fits).Select(l => "no stub: " + l.Text).Concat(unused.Select(s => "never called: " + s)).ToList();
        stubs.Clear();
        server.Reset();
        if (!failed && problems.Count > 0) throw new InvalidOperationException(string.Join("\n", problems));
    }

    public void Dispose() => server.Dispose();
    // lab:end
}
