using Xunit;

public static class ReportFile
{
    private static int users;
    public static int Clashes;

    public static void Write(string text)
    {
        if (Interlocked.Increment(ref users) > 1) Interlocked.Increment(ref Clashes);
        Thread.Sleep(120);
        Interlocked.Decrement(ref users);
    }
}

// lab:begin Step 5: these two classes must not run at the same time.
// lab:give
[Collection("report file")]
// lab:end
public class DayReportTests
{
    [Fact] public void Writes_today() => ReportFile.Write("today");
    [Fact] public void Writes_yesterday() => ReportFile.Write("yesterday");
}

// lab:begin Step 5: see above.
// lab:give
[Collection("report file")]
// lab:end
public class MonthReportTests
{
    [Fact] public void Writes_january() => ReportFile.Write("january");
    [Fact] public void Writes_february() => ReportFile.Write("february");
}
