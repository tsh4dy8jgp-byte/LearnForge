using LearnForge.Core;
using Xunit;

namespace LearnForge.Tests;

public sealed class ContentEngineSizeTests
{
    [Fact] public void Max_source_is_five_megabytes() => Assert.Equal(5_000_000, ContentEngine.MaxSourceBytes);

    [Fact]
    public void A_source_over_the_limit_is_rejected_with_the_limit_in_the_message()
    {
        var result = ContentEngine.Compile(new string(' ', ContentEngine.MaxSourceBytes + 1));
        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics, d => d.Message.Contains("5 MB"));
    }

    [Fact]
    public void A_source_between_two_and_five_megabytes_is_not_rejected_for_size()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "packs", "evidence-lab.json");
        var padded = File.ReadAllText(path).Replace("\"description\": \"Read a claim", "\"description\": \"" + new string('x', 3_000_000) + " Read a claim", StringComparison.Ordinal);
        Assert.True(System.Text.Encoding.UTF8.GetByteCount(padded) > 3_000_000);
        var result = ContentEngine.Compile(padded);
        Assert.DoesNotContain(result.Diagnostics, d => d.Message.Contains("MB"));
    }
}
