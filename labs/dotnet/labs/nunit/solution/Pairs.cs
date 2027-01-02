using NUnit.Framework;

public class Pairs
{
    public static readonly List<(string Browser, string Language, string Role)> Seen = [];

    // lab:begin Step 2: 36 tests are too many for every build.
    // lab:give [Test]
    [Test, Pairwise]
    // lab:end
    public void Shows_the_menu(
        [Values("chrome", "edge", "firefox", "safari")] string browser,
        [Values("en", "de", "kk")] string language,
        [Values("guest", "user", "admin")] string role) => Seen.Add((browser, language, role));
}
