using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public interface IRates
{
    int DiscountPercent(string tier);
}

public sealed class DefaultRates : IRates
{
    public int DiscountPercent(string tier) => string.Equals(tier, "gold", StringComparison.OrdinalIgnoreCase) ? 10 : 0;
}

public sealed record PriceResponse(int Cents, int DiscountedCents);
public sealed record MeResponse(string Name, string? Role);
public sealed record NoteRequest(string Text);
public sealed record NoteItem(int Id, string Owner, string Text);
public sealed record QuoteResponse(string Id, DateTimeOffset ExpiresAt, int Cents);
public sealed record AccessReport(int Owner, int Stranger, int Anonymous);

public sealed class NoteDb : IDisposable
{
    private readonly SqliteConnection connection;

    public NoteDb() : this("Data Source=:memory:") { }

    public NoteDb(string connectionString)
    {
        connection = new SqliteConnection(connectionString);
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS note (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                owner TEXT NOT NULL,
                text TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public NoteItem Add(string owner, string text)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO note (owner, text) VALUES (@owner, @text); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@owner", owner);
        cmd.Parameters.AddWithValue("@text", text);
        var id = Convert.ToInt32(cmd.ExecuteScalar());
        return new NoteItem(id, owner, text);
    }

    public NoteItem? Find(int id)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT id, owner, text FROM note WHERE id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? new NoteItem(reader.GetInt32(0), reader.GetString(1), reader.GetString(2)) : null;
    }

    public int Count()
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM note;";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Dispose() => connection.Dispose();
}

public sealed class QuoteStore
{
    private readonly Dictionary<string, QuoteResponse> quotes = new(StringComparer.Ordinal);
    public void Save(QuoteResponse quote) => quotes[quote.Id] = quote;
    public QuoteResponse? Find(string id) => quotes.GetValueOrDefault(id);
}

public sealed class AnonymousAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
        Task.FromResult(AuthenticateResult.NoResult());
}

public sealed class TestApi(WebApplication app, HttpClient client) : IAsyncDisposable
{
    public WebApplication App { get; } = app;
    public HttpClient Client { get; } = client;

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await App.DisposeAsync();
    }
}

public static class ShopApp
{
    public const string DefaultScheme = "Anonymous";

    public static WebApplicationBuilder CreateBuilder(Action<IServiceCollection>? configureTestServices = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<IRates, DefaultRates>();
        builder.Services.AddSingleton(_ => new NoteDb("Data Source=learnforge_shared_notes;Mode=Memory;Cache=Shared"));
        builder.Services.AddSingleton<QuoteStore>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddAuthentication(DefaultScheme)
            .AddScheme<AuthenticationSchemeOptions, AnonymousAuthHandler>(DefaultScheme, _ => { });
        builder.Services.AddAuthorization();
        configureTestServices?.Invoke(builder.Services);
        return builder;
    }

    public static void MapEndpoints(WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/price/{cents:int}", (int cents, string? tier, IRates rates) =>
        {
            var percent = tier is null ? 0 : rates.DiscountPercent(tier);
            return Results.Ok(new PriceResponse(cents, cents - (cents * percent / 100)));
        });

        app.MapGet("/me", (ClaimsPrincipal user) =>
            Results.Ok(new MeResponse(user.Identity?.Name ?? "", user.FindFirstValue(ClaimTypes.Role))))
            .RequireAuthorization();

        app.MapPost("/notes", (NoteRequest req, ClaimsPrincipal user, NoteDb db) =>
        {
            var owner = user.Identity!.Name!;
            return Results.Created($"/notes", db.Add(owner, req.Text));
        }).RequireAuthorization();

        app.MapGet("/notes", (NoteDb db) => Results.Ok(new { count = db.Count() }));

        app.MapGet("/notes/{id:int}", (int id, ClaimsPrincipal user, NoteDb db) =>
        {
            var note = db.Find(id);
            if (note is null) return Results.NotFound();
            return note.Owner == user.Identity?.Name ? Results.Ok(note) : Results.Forbid();
        }).RequireAuthorization();

        app.MapPost("/quotes", (TimeProvider clock, QuoteStore store) =>
        {
            var quote = new QuoteResponse("q-1", clock.GetUtcNow().AddMinutes(5), 1200);
            store.Save(quote);
            return Results.Created($"/quotes/{quote.Id}", quote);
        });

        app.MapGet("/quotes/{id}", (string id, TimeProvider clock, QuoteStore store) =>
        {
            var quote = store.Find(id);
            if (quote is null) return Results.NotFound();
            return clock.GetUtcNow() <= quote.ExpiresAt
                ? Results.Ok(quote)
                : Results.StatusCode(StatusCodes.Status410Gone);
        });
    }
}
