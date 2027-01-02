using Labs.Checks;

/// <summary>A real repository in a temporary folder. It knows nothing of your own repositories and settings.</summary>
public sealed class Scene : IDisposable
{
    private static int count;
    private readonly string folder = Path.GetFullPath($"shop{++count}");
    public Repo Repo { get; }

    public Scene(string mainPrice = "round=down\n")
    {
        try { using var git = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git", "--version") { RedirectStandardOutput = true }); git!.WaitForExit(); }
        catch (System.ComponentModel.Win32Exception) { Check.Skip("This step needs Git, and the command git was not found. Install it from git-scm.com."); }
        Directory.CreateDirectory(folder);
        Repo = new Repo(folder);
        Repo.Git("init", "--quiet", "-b", "main");
        Commit("price.txt", "round=up\n", "First version"); Repo.Git("tag", "-a", "v1.3.0", "-m", "1.3.0");
        Commit("price.txt", "round=down\n", "Round prices down"); Repo.Git("tag", "-a", "v1.4.0", "-m", "1.4.0");
        Commit("search.txt", "half a search\n", "New search, part 1 (unfinished)");
        if (mainPrice != "round=down\n") Commit("price.txt", mainPrice, "Add the currency");
        Commit("cart.txt", "half a cart\n", "New cart, part 1 (unfinished)");
    }
    public void Commit(string file, string text, string subject) { Repo.Write(file, text); Repo.Git("add", "."); Repo.Git("commit", "--quiet", "-m", subject); }
    public string Hash(string name) => Repo.Git("rev-parse", name + "^{commit}");
    public bool Has(string branch, string commit) => Repo.Try("merge-base", "--is-ancestor", commit, branch);
    public string Show(string place, string file) => Repo.Try("cat-file", "-e", $"{place}:{file}") ? Repo.Git("show", $"{place}:{file}") : "no such file";
    public void Dispose()
    {
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
        try { Directory.Delete(folder, recursive: true); } catch (IOException) { }
    }
    /// <summary>A command of Git that fails is a result of the step, and not a crash.</summary>
    public static void Run(Action action, string look) { try { action(); } catch (GitException error) { Check.Fail("commands that Git accepts", error.Message, look); } }
}

public static class Step1
{
    public static void Run()
    {
        foreach (var (test, stages, what) in new (TestInfo, Stage[], string)[] {
            (new(false, false, 0.1), [Stage.Commit], "a quick test without the shop"),
            (new(false, false, 300), [Stage.Acceptance], "a test without the shop that takes 5 minutes"),
            (new(true, true, 5), [Stage.Acceptance], "a test that needs the shop and changes data"),
            (new(true, false, 5), [Stage.Acceptance, Stage.Production], "a quick test that needs the shop and only reads"),
            (new(true, false, 60), [Stage.Acceptance], "a slow test that needs the shop and only reads") })
            Check.Sequence(stages, Pipeline.StagesOf(test), $"the stages of {what}", "Pipeline.StagesOf");
    }
}

public static class Step2
{
    public static void Run()
    {
        foreach (var (build, automatic, next, what) in new (Build, bool, string, string)[] {
            (new(true, false), false, "wait for approval", "continuous delivery: a green build"), (new(true, true), false, "deploy", "continuous delivery: a green build with an approval"),
            (new(true, false), true, "deploy", "continuous deployment: a green build"), (new(false, true), false, "stop", "continuous delivery: a red build with an approval"), (new(false, false), true, "stop", "continuous deployment: a red build") })
            Check.Equal(next, Pipeline.Next(build, automatic), what, "Pipeline.Next");
    }
}

public static class Step3
{
    public static void Run()
    {
        using var scene = new Scene();
        string[] found = [];
        Scene.Run(() => found = Hotfix.NotInProduction(scene.Repo), "Hotfix.NotInProduction");
        Check.Sequence(["New cart, part 1 (unfinished)", "New search, part 1 (unfinished)"], found, "the commits that are not in production", "Hotfix.NotInProduction");
        scene.Repo.Git("tag", "-a", "v1.5.0", "-m", "1.5.0"); scene.Commit("menu.txt", "half a menu\n", "New menu (unfinished)");
        Scene.Run(() => found = Hotfix.NotInProduction(scene.Repo), "Hotfix.NotInProduction");
        Check.Sequence(["New menu (unfinished)"], found, "the commits that are not in production after release 1.5.0", "Hotfix.NotInProduction: ask for the newest tag");
    }
}

public static class Step4
{
    public static void Run()
    {
        using var scene = new Scene();
        var (main, tag) = (scene.Hash("main"), scene.Hash("v1.4.0"));
        Scene.Run(() => Hotfix.Release(scene.Repo), "Hotfix.Release");
        Check.That(scene.Repo.Try("rev-parse", "--verify", "--quiet", "v1.4.1"), "a tag v1.4.1", "there is none", "Hotfix.Release");
        Check.That(scene.Repo.Try("rev-parse", "--verify", "--quiet", "refs/heads/hotfix/1.4.1"), "a branch hotfix/1.4.1", "there is none", "Hotfix.Release");
        var extra = scene.Repo.Git("log", "--format=%s", "v1.4.0..v1.4.1").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Check.That(!extra.Any(s => s.Contains("unfinished")), "a release without unfinished work", string.Join(", ", extra), "Hotfix.Release: where does the branch start?");
        Check.Equal(1, extra.Length, "the number of commits between v1.4.0 and v1.4.1", "Hotfix.Release");
        Check.Equal(tag, scene.Hash("v1.4.1^"), "the deployed commit as the parent", "Hotfix.Release: inspect ancestry");
        Check.Equal(scene.Hash("hotfix/1.4.1"), scene.Hash("v1.4.1"), "the reviewed branch tip under the release tag", "Hotfix.Release: tag the reviewed fix");
        Check.Equal("price.txt", scene.Repo.Git("diff", "--name-only", "v1.4.0", "v1.4.1"), "only the rounding file changed", "Hotfix.Release: inspect the whole release tree");
        Check.Equal("round=half-up", scene.Show("v1.4.1", "price.txt"), "price.txt in v1.4.1", "Hotfix.Release");
        Check.Equal("tag", scene.Repo.Git("cat-file", "-t", "v1.4.1"), "the type of an annotated tag", "Hotfix.Release: -a and -m");
        Check.That(scene.Hash("main") == main && scene.Hash("v1.4.0") == tag, "main and v1.4.0 as before", "one of them has moved", "Hotfix.Release");
    }
}

public static class Step5
{
    public static void Run()
    {
        using var scene = new Scene();
        Scene.Run(() => Hotfix.Release(scene.Repo), "Hotfix.Release");
        var (main, release) = (scene.Hash("main"), scene.Hash("v1.4.1"));
        Scene.Run(() => Hotfix.BringBack(scene.Repo), "Hotfix.BringBack");
        Check.Equal("round=half-up", scene.Show("main", "price.txt"), "the fix on main", "Hotfix.BringBack");
        Check.Equal("half a cart", scene.Show("main", "cart.txt"), "the unfinished work on main", "Hotfix.BringBack");
        Check.That(scene.Has("main", main), "a main that keeps its old commits", "they are gone", "Hotfix.BringBack");
        Check.Equal(release, scene.Hash("v1.4.1"), "the commit of v1.4.1, which must not move", "Hotfix.BringBack");
    }
}

public static class Step6
{
    public static void Run()
    {
        using var scene = new Scene("round=down currency=EUR\n");
        Scene.Run(() => Hotfix.Release(scene.Repo), "Hotfix.Release");
        var main = scene.Hash("main");
        Scene.Run(() => Hotfix.BringBackWithConflict(scene.Repo), "Hotfix.BringBackWithConflict");
        Check.Equal("round=half-up currency=EUR", scene.Show("main", "price.txt"), "price.txt on main, with both changes", "Hotfix.BringBackWithConflict");
        Check.Equal("", scene.Repo.Git("status", "--porcelain"), "nothing that is still open", "Hotfix.BringBackWithConflict: finish the merge");
        Check.That(scene.Has("main", main) && scene.Has("main", "v1.4.1"), "a main that contains its old commits and v1.4.1", "one of them is missing", "Hotfix.BringBackWithConflict");
    }
}

public static class Step7
{
    public static void Run()
    {
        using var scene = new Scene();
        scene.Commit("price.txt", "round=never\n", "Stop rounding");
        var pulled = scene.Hash("main");
        Scene.Run(() => Hotfix.TakeBack(scene.Repo), "Hotfix.TakeBack");
        Check.Equal("round=down", scene.Show("main", "price.txt"), "price.txt on main", "Hotfix.TakeBack");
        Check.That(scene.Has("main", pulled), "a history that still has the commit that others have pulled", "it is gone", "Hotfix.TakeBack");
        Check.Equal("half a cart", scene.Show("main", "cart.txt"), "the work of the others", "Hotfix.TakeBack");
    }
}

public static class Step8
{
    public static void Run()
    {
        using var scene = new Scene();
        for (var i = 1; i <= 16; i++) scene.Commit("count.txt", i + "\n", "Change " + i);
        foreach (var bad in new[] { 1, 11, 16 })
        {
            var runs = 0; var found = "";
            scene.Repo.Git("switch", "--quiet", "main"); scene.Repo.Git("tag", "-f", "good", "main~16");
            Scene.Run(() => found = FirstBad.Find(scene.Repo, "good", "main", repo => { runs++; return !File.Exists(Path.Combine(repo.Folder, "count.txt")) || int.Parse(repo.Read("count.txt")) < bad; }), "FirstBad.Find");
            Check.Equal("Change " + bad, scene.Repo.Git("log", "-1", "--format=%s", found.Length > 0 ? found : "good"), "the first commit with the fault", "FirstBad.Find");
            Check.That(runs <= 4, "at most 4 test runs for 16 commits", $"{runs} test runs", "FirstBad.Find");
            Check.Equal("main", scene.Repo.Git("branch", "--show-current"), "the branch afterwards", "FirstBad.Find");
        }
        try { FirstBad.Find(scene.Repo, "good", "main", _ => throw new TimeoutException()); } catch (TimeoutException) { }
        Check.Equal("main", scene.Repo.Git("branch", "--show-current"), "the branch after a test that throws", "FirstBad.Find");
    }
}
