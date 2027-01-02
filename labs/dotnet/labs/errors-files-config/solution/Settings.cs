using Microsoft.Extensions.Configuration;

public sealed class TestSettings
{
    public string BaseUrl { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 30;
    public bool Headless { get; set; } = true;
}

public static class Settings
{
    /// <summary>
    /// testsettings.json, then testsettings.ENVIRONMENT.json if it exists, then variables such as TEST_BaseUrl. Later sources win.
    /// </summary>
    public static IConfiguration Read(string folder, string environment)
    {
        // lab:begin Step 7: ConfigurationBuilder adds sources in the order of their priority, lowest first.
        return new ConfigurationBuilder()
            .SetBasePath(folder)
            .AddJsonFile("testsettings.json")
            .AddJsonFile($"testsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables("TEST_")
            .Build();
        // lab:end
    }

    /// <summary>Binds the settings. A BaseUrl that is missing or not absolute is an InvalidOperationException that names the key.</summary>
    public static TestSettings Bind(IConfiguration configuration)
    {
        // lab:begin Step 8: fail at the start, with a message that names BaseUrl, and not in the middle of a test.
        var settings = configuration.Get<TestSettings>() ?? new();
        if (!Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
            throw new InvalidOperationException($"BaseUrl must be an absolute address, but it is \"{settings.BaseUrl}\". Set it in testsettings.json or TEST_BaseUrl.");
        return settings;
        // lab:end
    }
}
