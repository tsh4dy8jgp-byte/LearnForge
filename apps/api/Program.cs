using System.Net;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using LearnForge.Api;
using LearnForge.Api.Endpoints;
using LearnForge.Api.Startup;
using LearnForge.Api.Services.Plugins;
using LearnForge.Core;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = ContentEngine.MaxSourceBytes);
var trustedProxies = builder.Configuration.GetSection("Proxy:KnownProxies").Get<string[]>() ?? [];
if (trustedProxies.Length > 0)
{
    var addresses = trustedProxies.Select(IPAddress.Parse).ToArray();
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
        options.ForwardLimit = 1;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        foreach (var address in addresses) options.KnownProxies.Add(address);
    });
}
if (builder.Configuration["Database:Provider"] == "Postgres")
{
    builder.Services.AddDbContext<PostgresDb>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Database")));
    builder.Services.AddScoped<AppDb>(s => s.GetRequiredService<PostgresDb>());
}
else builder.Services.AddDbContext<AppDb>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Database") ?? "Data Source=data/learnforge.db"));
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.RespectNullableAnnotations = true;
    o.SerializerOptions.RespectRequiredConstructorParameters = true;
    // Strict numbers keep the OpenAPI schema (and the generated TypeScript) typed as number, not number | string.
    o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});
builder.Services.AddIdentity<User, IdentityRole>(options =>
{
    options.Password.RequiredLength = 12;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
}).AddEntityFrameworkStores<AppDb>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "learnforge-session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing") ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(o =>
{
    o.HeaderName = "X-CSRF-TOKEN";
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing") ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "data"));
var keyDirectory = builder.Configuration["DataProtection:KeyDirectory"] ?? Path.Combine(builder.Environment.ContentRootPath, "data", "keys");
builder.Services.AddDataProtection().SetApplicationName("LearnForge").PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<AttemptService>();
builder.Services.AddSingleton<ReleaseCache>();
builder.Services.AddScoped<DesignStore>();
builder.Services.AddSingleton<LearnForge.Api.Services.Marketplace.MarketplaceCatalog>();
builder.Services.AddHttpClient<PluginProvider>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(12);
    client.MaxResponseContentBufferSize = 1024 * 1024;
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
builder.Services.AddHttpClient<GitHubAuthorization>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(12);
    client.MaxResponseContentBufferSize = 64 * 1024;
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
builder.Services.AddScoped<LearningRecordService>();
builder.Services.AddScoped<FlashcardService>();
builder.Services.AddScoped<InlineAnswerService>();
builder.Services.AddOptions<SiteSettings>().Bind(builder.Configuration.GetSection("Site"))
    .Validate(settings => settings.IsValid(), "Invalid Site settings. Check layout, color scheme, pack designs, text lengths, locale, home page, font, local logo path and primary-color contrast (4.5:1).")
    .ValidateOnStart();
builder.Services.AddHostedService<ExpiryWorker>();
builder.Services.AddSingleton<SeededPackFiles>();
builder.Services.AddHostedService<PackWatcher>();
builder.Services.AddOpenApi();
// .NET 10 minimal API validation: DataAnnotations on request records are enforced before handlers run.
builder.Services.AddValidation();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // The exporter has two process slots for the whole server; one client may hold at most one of them.
    o.AddPolicy("exports", ctx => RateLimitPartition.Get(
        ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => RateLimiter.CreateChained(new ConcurrencyLimiter(new ConcurrencyLimiterOptions { PermitLimit = 1, QueueLimit = 0 }),
            new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }))));
});
var app = builder.Build();
if (trustedProxies.Length > 0) app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Cache-Control"] = "no-store";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
    try { await next(context); }
    catch (DomainError e) { await Results.Problem(e.Message, statusCode: e.Status).ExecuteAsync(context); }
    catch (DbUpdateConcurrencyException) { await Results.Problem("A newer version exists. Reload and retry.", statusCode: 409).ExecuteAsync(context); }
    catch (DbUpdateException) { await Results.Problem("The operation conflicts with an existing record. Refresh and retry.", statusCode: 409).ExecuteAsync(context); }
    catch (BadHttpRequestException) { await Results.Problem("Invalid request body.", statusCode: 400).ExecuteAsync(context); }
    catch (Exception e)
    {
        app.Logger.LogError("Request {TraceId} failed: {ErrorType}", context.TraceIdentifier, e.GetType().Name);
        await Results.Problem("An unexpected error occurred.", statusCode: 500).ExecuteAsync(context);
    }
});
if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing")) app.UseHsts();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api") && !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
    {
        try { await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context); }
        catch (AntiforgeryValidationException) { await Results.Problem("Security token expired. Refresh the page.", statusCode: 400).ExecuteAsync(context); return; }
    }
    await next(context);
});
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.MapGet("/health", async (AppDb db) => await db.Database.CanConnectAsync() ? Results.Ok(new HealthResponse("healthy")) : Results.StatusCode(503));
app.MapGet("/api/site-settings", (Microsoft.Extensions.Options.IOptions<SiteSettings> settings) => settings.Value);
app.MapAuth();
app.MapCatalog();
app.MapLearner();
app.MapAttempts();
app.MapAuthoring();
app.MapFlashcards();
app.MapMarketplace();
app.MapPlugins();

// Build-time OpenAPI generation runs this entry point with a mock server; it must not touch a database.
var generatingOpenApiDocument = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
if (!generatingOpenApiDocument && !await DatabaseInitializer.RunAsync(app, args)) return;
app.Run();
