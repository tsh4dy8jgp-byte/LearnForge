public enum Stage { Commit, Acceptance, Production }

public record TestInfo(bool NeedsShop, bool ChangesData, double Seconds) { public TimeSpan Time => TimeSpan.FromSeconds(Seconds); }

public record Build(bool Green, bool Approved);

public static class Pipeline
{
    /// <summary>
    /// Commit: runs for each push, without a deployed shop. Only tests of up to 10 seconds.
    /// Acceptance: everything that needs the deployed shop, and everything that is too slow for the first stage.
    /// Production: after a deployment. Only tests that need the shop, change no data, and take up to 10 seconds. They run in Acceptance too.
    /// </summary>
    public static Stage[] StagesOf(TestInfo test)
    {
        // lab:begin Step 1: the stages in the order of the enum.
        if (!test.NeedsShop) return [test.Time > TimeSpan.FromSeconds(10) ? Stage.Acceptance : Stage.Commit];
        if (test.ChangesData || test.Time > TimeSpan.FromSeconds(10)) return [Stage.Acceptance];
        return [Stage.Acceptance, Stage.Production];
        // lab:end
    }

    /// <summary>"stop", "wait for approval" or "deploy". automatic is true for continuous deployment, and false for continuous delivery.</summary>
    public static string Next(Build build, bool automatic)
    {
        // lab:begin Step 2: what is asked first?
        if (!build.Green) return "stop";
        return automatic || build.Approved ? "deploy" : "wait for approval";
        // lab:end
    }
}
