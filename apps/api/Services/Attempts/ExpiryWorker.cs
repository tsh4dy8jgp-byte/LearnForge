using Microsoft.EntityFrameworkCore;

namespace LearnForge.Api.Services.Attempts;

public sealed class ExpiryWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<ExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                foreach (var id in await DueIds(stoppingToken))
                    await ExpireOne(id, stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException) { logger.LogError("Expiry sweep failed: {Type}", e.GetType().Name); }
        }
    }

    private async Task<string[]> DueIds(CancellationToken cancellation)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var now = clock.GetUtcNow().UtcDateTime;
        return await db.Attempts.Where(a => a.Status == AttemptStatus.InProgress && a.Mode == AssessmentMode.Mock && a.Deadline <= now)
            .OrderBy(a => a.Deadline).ThenBy(a => a.Id).Select(a => a.Id).Take(100).ToArrayAsync(cancellation);
    }

    private async Task ExpireOne(string id, CancellationToken cancellation)
    {
        try
        {
            // Each attempt has its own save and change tracker, so a failure cannot roll back other completions.
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var attempt = await db.Attempts.SingleOrDefaultAsync(a => a.Id == id, cancellation);
            if (attempt is not null)
                await scope.ServiceProvider.GetRequiredService<AttemptService>().Expire(attempt, cancellation);
        }
        catch (DbUpdateConcurrencyException) { /* Another request saved this attempt. The next sweep checks it again. */ }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError("Could not expire attempt {AttemptId}: {Type}", id, e.GetType().Name);
        }
    }
}
