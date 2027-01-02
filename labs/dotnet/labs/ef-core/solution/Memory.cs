// lab:begin Write Memory.VerifyStateAsync(options, orderId) returning the persisted order state from a fresh untracked Shop context.
using Microsoft.EntityFrameworkCore;

public static class Memory
{
    public static async Task<string?> VerifyStateAsync(DbContextOptions<Shop> options, int orderId)
    {
        await using var verify = new Shop(options);
        return await verify.Orders
            .AsNoTracking()
            .Where(o => o.Id == orderId)
            .Select(o => o.State)
            .SingleOrDefaultAsync();
    }
}
// lab:end
