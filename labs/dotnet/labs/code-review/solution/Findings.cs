public enum Kind { AsyncVoid, SwallowedException, SharedDriver, AbsoluteXPath, PoorAssertion }

public record Finding(string File, int Line, Kind Kind);

/// <summary>Your review. The three files of the pull request are in the folder pull-request. They are text files, so nobody compiles them.</summary>
public static class Findings
{
    public static readonly Finding[] All =
    [
        // lab:begin Steps 1 to 3: one line for each real fault, such as new("Browser.txt", 1, Kind.SharedDriver),
        // lab:give
        new("UploadHelper.txt", 9, Kind.AsyncVoid),
        new("Browser.txt", 5, Kind.SharedDriver),
        new("CheckoutTests.txt", 11, Kind.AbsoluteXPath),
        new("CheckoutTests.txt", 19, Kind.SwallowedException),
        new("CheckoutTests.txt", 23, Kind.PoorAssertion),
        // lab:end
    ];

    /// <summary>All five kinds, the most damaging one first.</summary>
    // lab:begin Step 4: in which order would you talk about them?
    // lab:give public static readonly Kind[] Ranked = [];
    public static readonly Kind[] Ranked = [Kind.AsyncVoid, Kind.SwallowedException, Kind.SharedDriver, Kind.AbsoluteXPath, Kind.PoorAssertion];
    // lab:end
}
