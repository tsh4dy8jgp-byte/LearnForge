/// <summary>Likelihood and Damage go from 1 to 5. They are opinions of the team, so discuss them before you sort by them.</summary>
public record Candidate(string Name, string Area, int Likelihood, int Damage, double Hours) { public int Risk => Likelihood * Damage; }

public static class Strategy
{
    public static Candidate[] Choose(IEnumerable<Candidate> all, double hours)
    {
        // lab:begin Step 4: risk first, then price.
        var left = hours;
        List<Candidate> chosen = [];
        foreach (var candidate in all.OrderByDescending(c => c.Risk).ThenBy(c => c.Hours))
        {
            if (candidate.Hours > left) continue;
            chosen.Add(candidate);
            left -= candidate.Hours;
        }
        return [.. chosen];
        // lab:end
    }

    /// <summary>First "not tested: NAME, risk N" for each candidate that was not chosen, the largest risk first. Equal ones keep their order. Then "no test at all: AREA" for each area without a chosen test.</summary>
    public static string[] LeftOut(Candidate[] all, Candidate[] chosen, string[] areas)
    {
        // lab:begin Step 5: candidates first, then areas.
        return
        [
            .. all.Except(chosen).OrderByDescending(c => c.Risk).Select(c => $"not tested: {c.Name}, risk {c.Risk}"),
            .. areas.Where(area => !chosen.Any(c => c.Area == area)).Select(area => $"no test at all: {area}"),
        ];
        // lab:end
    }
}
