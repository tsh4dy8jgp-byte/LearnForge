// lab:begin Write Memory.StubTransientThenCreated(server) configuring POST /orders to answer 503 on the first call and 201 with body "created" on every later call using a WireMock scenario.
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

public static class Memory
{
    public static void StubTransientThenCreated(WireMockServer server)
    {
        server.Given(Request.Create().WithPath("/orders").UsingPost())
            .InScenario("order-retry")
            .WillSetStateTo("ready")
            .RespondWith(Response.Create().WithStatusCode(503));

        server.Given(Request.Create().WithPath("/orders").UsingPost())
            .InScenario("order-retry")
            .WhenStateIs("ready")
            .WillSetStateTo("ready")
            .RespondWith(Response.Create().WithStatusCode(201).WithBody("created"));
    }
}
// lab:end
