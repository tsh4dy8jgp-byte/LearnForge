using WireMock.Matchers;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

public static class Stubs
{
    public static void Tea(WireMockServer server)
    {
        // lab:begin Step 1: one request, one answer.
        server.Given(Request.Create().WithPath("/products/tea").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithHeader("Content-Type", "application/json").WithBodyAsJson(new { name = "tea", cents = 450 }));
        // lab:end
    }

    public static void Payments(WireMockServer server)
    {
        // lab:begin Step 2: this stub accepts every payment.
        // lab:give server.Given(Request.Create().WithPath("/payments").UsingPost())
        // lab:give     .RespondWith(Response.Create().WithStatusCode(201));
        server.Given(Request.Create().WithPath("/payments").UsingPost().WithHeader("Authorization", "Bearer test").WithBody(new JsonPartialMatcher(new { currency = "EUR" })))
            .RespondWith(Response.Create().WithStatusCode(201));
        // lab:end
    }

    public static void Recovers(WireMockServer server)
    {
        // lab:begin Step 3: two stubs for one address, and a state that decides.
        server.Given(Request.Create().WithPath("/stock").UsingGet()).InScenario("stock").WillSetStateTo("back")
            .RespondWith(Response.Create().WithStatusCode(503));
        server.Given(Request.Create().WithPath("/stock").UsingGet()).InScenario("stock").WhenStateIs("back").WillSetStateTo("back")
            .RespondWith(Response.Create().WithStatusCode(200).WithBody("12"));
        // lab:end
    }

    public static void Slow(WireMockServer server)
    {
        // lab:begin Step 4: an answer that comes too late.
        server.Given(Request.Create().WithPath("/slow").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithDelay(TimeSpan.FromSeconds(10)));
        // lab:end
    }

    public static void Garbage(WireMockServer server)
    {
        // lab:begin Step 4: a 200 with a broken body.
        server.Given(Request.Create().WithPath("/broken").UsingGet())
            .RespondWith(Response.Create().WithFault(FaultType.MALFORMED_RESPONSE_CHUNK));
        // lab:end
    }

    public static IReadOnlyList<string> Keys(WireMockServer server)
    {
        // lab:begin Step 5: look into the log.
        return server.LogEntries.Select(e => e.RequestMessage!).Where(r => r.Path == "/orders")
            .Where(r => r.Headers?.ContainsKey("Idempotency-Key") == true).Select(r => r.Headers!["Idempotency-Key"][0]).ToArray();
        // lab:end
    }

    public static IReadOnlyList<string> Unmatched(WireMockServer server)
    {
        // lab:begin Step 6: no stub has answered these.
        return server.LogEntries.Where(e => e.RequestMatchResult?.IsPerfectMatch != true)
            .Select(e => $"{e.RequestMessage!.Method} {e.RequestMessage.Path}").ToArray();
        // lab:end
    }
}
