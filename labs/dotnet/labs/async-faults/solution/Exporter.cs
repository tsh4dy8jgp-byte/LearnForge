/// <summary>Loads each report and writes it. A failure reaches the caller, and the token ends the work.</summary>
public sealed class Exporter(Func<string, CancellationToken, Task<string>> load, Func<string, Task> write)
{
    // lab:begin Step 8: three faults that compile, and that a quick review misses.
    // lab:give public Task<int> Export(string[] names, CancellationToken cancel)
    // lab:give {
    // lab:give     var count = 0;
    // lab:give     foreach (var name in names)
    // lab:give     {
    // lab:give         var text = load(name, CancellationToken.None).Result;
    // lab:give         Save(text);
    // lab:give         count++;
    // lab:give     }
    // lab:give     return Task.FromResult(count);
    // lab:give }
    // lab:give
    // lab:give private async void Save(string text) => await write(text);
    public async Task<int> Export(string[] names, CancellationToken cancel)
    {
        var count = 0;
        foreach (var name in names)
        {
            var text = await load(name, cancel);
            await Save(text);
            count++;
        }
        return count;
    }

    private async Task Save(string text) => await write(text);
    // lab:end
}
