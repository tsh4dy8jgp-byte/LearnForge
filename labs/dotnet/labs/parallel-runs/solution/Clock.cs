using NUnit.Framework;

/// <summary>Old code. The plan is to replace it with a TimeProvider that each test creates for itself.</summary>
public static class Clock
{
    public static DateOnly Today = new(2027, 1, 4);
}

[Parallelizable(ParallelScope.Children)]
public class ClockTests
{
    [Test] public void Price() => Assert.That(Clock.Today.Year, Is.EqualTo(2027));
    [Test] public void Tax() => Assert.That(Clock.Today.Month, Is.EqualTo(1));

    // lab:begin Step 4: these two change the clock for everybody.
    // lab:give [Test]
    // lab:give public void Leap_day() => With(new(2028, 2, 29), () => Assert.That(Clock.Today.AddYears(1).Day, Is.EqualTo(28)));
    // lab:give
    // lab:give [Test]
    // lab:give public void New_year() => With(new(2026, 12, 31), () => Assert.That(Clock.Today.AddDays(1).Year, Is.EqualTo(2027)));
    [Test, NonParallelizable]
    public void Leap_day() => With(new(2028, 2, 29), () => Assert.That(Clock.Today.AddYears(1).Day, Is.EqualTo(28)));

    [Test, NonParallelizable]
    public void New_year() => With(new(2026, 12, 31), () => Assert.That(Clock.Today.AddDays(1).Year, Is.EqualTo(2027)));
    // lab:end

    private static void With(DateOnly day, Action test)
    {
        var before = Clock.Today;
        Clock.Today = day;
        try { Thread.Sleep(20); test(); }
        finally { Clock.Today = before; }
    }
}
