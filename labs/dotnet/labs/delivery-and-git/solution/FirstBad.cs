/// <summary>
/// Find(repo, good, bad, works) returns the hash of the first commit that has the fault.
/// - good is known to work, and bad is known to be broken. Do not test them again. All commits after the first bad one are bad too.
/// - works(repo) looks at the files as they are in the folder now, so switch to a commit before you call it: git switch --detach HASH.
/// - 16 commits need at most 4 calls of works.
/// - Afterwards the repository is on the branch on which it was before, also when works throws.
/// </summary>
public static class FirstBad
{
    public static string Find(Repo repo, string good, string bad, Func<Repo, bool> works)
    {
        // lab:begin Challenge: fulfil the contract above, without git bisect.
        var branch = repo.Git("branch", "--show-current");
        var commits = repo.Git("rev-list", "--reverse", $"{good}..{bad}").Split('\n');
        return Search();

        string Search()
        {
            var (good, bad) = (-1, commits.Length - 1);
            try
            {
                while (bad - good > 1)
                {
                    var middle = (good + bad) / 2;
                    repo.Git("switch", "--quiet", "--detach", commits[middle]);
                    if (works(repo)) good = middle; else bad = middle;
                }
                return commits[bad];
            }
            finally { repo.Git("switch", "--quiet", branch); }
        }
        // lab:end
    }
}
