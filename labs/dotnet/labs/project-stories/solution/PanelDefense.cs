using System.Text.RegularExpressions;

namespace ProjectStories;

public enum ProbeKind { MissingMetricHonesty, PersonalRoleScope, FailureLesson }
public sealed record ProbeAnswer(ProbeKind Kind, string Text, int MaxWords);
public readonly record struct ProbeAudit(bool AllPassed, string[] Issues);

public static class PanelDefense
{
    private static readonly string[] HonestyPhrases =
    [
        "not tracked", "did not measure", "didn't measure", "no baseline", "don't have", "do not have"
    ];

    private static readonly string[] FabricatedPhrases =
    [
        "guaranteed", "zero bugs", "exactly 100%"
    ];

    private static readonly string[] RoleActionVerbs =
    [
        "owned", "wrote", "built", "decided", "isolated", "configured", "replaced", "debugged"
    ];

    private static readonly string[] FailureWords =
    [
        "failed", "missed", "broke", "wrong", "mistake", "delayed", "cost", "regressed", "gap"
    ];

    private static readonly string[] ChangeWords =
    [
        "now", "next time", "since then", "added", "changed", "switched", "enforced", "automated"
    ];

    /// <summary>
    /// Audits answers to all 3 adversarial panel probes:
    /// - MissingMetricHonesty: acknowledges unmeasured data and avoids fabricated certainty.
    /// - PersonalRoleScope: uses whole-word I/my/me and names a concrete personal action verb.
    /// - FailureLesson: names both what went wrong/cost and what changed afterward.
    /// Every answer must also stay within its MaxWords budget.
    /// </summary>
    public static ProbeAudit AuditPanelAnswers(IEnumerable<ProbeAnswer> answers)
    {
        // lab:begin Check that all 3 ProbeKind entries are present, each stays within MaxWords, and each satisfies its probe-specific evidence rule.
        var all = answers.ToArray();
        var issues = new List<string>();

        foreach (var kind in Enum.GetValues<ProbeKind>())
        {
            if (!all.Any(a => a.Kind == kind))
                issues.Add($"missing probe: {kind}");
        }

        foreach (var answer in all)
        {
            var words = Pitch.CountWords(answer.Text);
            if (words > answer.MaxWords)
                issues.Add($"{answer.Kind}: over word budget ({words} > {answer.MaxWords})");

            var lower = (answer.Text ?? "").ToLowerInvariant();
            switch (answer.Kind)
            {
                case ProbeKind.MissingMetricHonesty:
                    if (!HonestyPhrases.Any(p => lower.Contains(p, StringComparison.Ordinal)))
                        issues.Add($"{answer.Kind}: must state clearly what was not measured");
                    if (FabricatedPhrases.Any(p => lower.Contains(p, StringComparison.Ordinal)))
                        issues.Add($"{answer.Kind}: contains fabricated certainty");
                    break;
                case ProbeKind.PersonalRoleScope:
                    var hasPronoun = SingularPronoun.IsMatch(answer.Text ?? "");
                    var hasAction = RoleActionVerbs.Any(v => Regex.IsMatch(lower, $@"\b{Regex.Escape(v)}\b"));
                    if (!hasPronoun || !hasAction)
                        issues.Add($"{answer.Kind}: must name personal role with I/my/me and a concrete verb");
                    break;
                case ProbeKind.FailureLesson:
                    var hasFailure = FailureWords.Any(w => lower.Contains(w, StringComparison.Ordinal));
                    var hasChange = ChangeWords.Any(w => lower.Contains(w, StringComparison.Ordinal));
                    if (!hasFailure || !hasChange)
                        issues.Add($"{answer.Kind}: must state what went wrong and what changed afterward");
                    break;
            }
        }

        return new ProbeAudit(issues.Count == 0, issues.ToArray());
        // lab:end
    }

    private static readonly Regex SingularPronoun = new(@"\b(I|my|me)\b", RegexOptions.IgnoreCase);
}
