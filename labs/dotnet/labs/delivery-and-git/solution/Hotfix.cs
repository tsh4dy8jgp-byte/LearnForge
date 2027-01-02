/// <summary>Write the commands of Git that you would type, such as repo.Git("switch", "main"). The checks look at the history afterwards, and not at your commands.</summary>
public static class Hotfix
{
    public static string[] NotInProduction(Repo repo)
    {
        // lab:begin Step 3: what has main that the newest tag has not?
        var tag = Production(repo);
        return repo.Git("log", "--format=%s", $"{tag}..main").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        // lab:end
    }

    public static void Release(Repo repo)
    {
        // lab:begin Step 4: branch, change, commit, tag.
        repo.Git("switch", "-c", "hotfix/1.4.1", Production(repo));
        repo.Write("price.txt", repo.Read("price.txt").Replace("round=down", "round=half-up"));
        repo.Git("commit", "-am", "Round prices half up");
        repo.Git("tag", "-a", "v1.4.1", "-m", "Round prices half up");
        // lab:end
    }

    public static void BringBack(Repo repo)
    {
        // lab:begin Step 5: the fix belongs to the next release too.
        repo.Git("switch", "main");
        repo.Git("merge", "--no-edit", "hotfix/1.4.1");
        // lab:end
    }

    public static void BringBackWithConflict(Repo repo)
    {
        // lab:begin Step 6: the merge stops. Write the line with both changes, and finish.
        repo.Git("switch", "main");
        if (repo.Try("merge", "--no-edit", "hotfix/1.4.1")) return;
        repo.Write("price.txt", "round=half-up currency=EUR\n");
        repo.Git("add", "price.txt");
        repo.Git("commit", "--no-edit");
        // lab:end
    }

    public static void TakeBack(Repo repo)
    {
        // lab:begin Step 7: others have pulled the last commit of main.
        repo.Git("switch", "main");
        repo.Git("revert", "--no-edit", "HEAD");
        // lab:end
    }

    // lab:begin You may put helpers here.
    // lab:give
    private static string Production(Repo repo) => repo.Git("describe", "--tags", "--abbrev=0", "main");
    // lab:end
}
