public enum Verdict
{
    Keep,
    Strengthen,
    Reject
}

public enum ReasonCode
{
    Valid,
    BoundaryMissing,
    WeakAssertion,
    HallucinatedApi,
    SelfComparison,
    AlwaysPass,
    MissingAssertion,
    CopiedBuggyConstant,
    WeakenedInDiff,
    FlakyAcrossRuns
}

public sealed record AiTestCandidate(
    string Id,
    string Snippet,
    string? Diff,
    double PassRate,
    bool CoversBoundary,
    bool UsesWeakMatcher);

public sealed record TriageDecision(string Id, Verdict Verdict, ReasonCode Reason);

/// <summary>
/// Challenge: classify 12 recorded AI-generated tests as Keep, Strengthen, or Reject.
/// Priority order:
/// 1. Reject if ApiGuard finds unknown calls -> HallucinatedApi
/// 2. Reject if AssertionAudit finds MissingAssertion / AlwaysPass / SelfComparison / CopiedBuggyConstant
/// 3. Reject if DiffGuard finds weakened assertions in Diff -> WeakenedInDiff
/// 4. Reject if PassRate < 0.80 -> FlakyAcrossRuns
/// 5. Strengthen if UsesWeakMatcher -> WeakAssertion
/// 6. Strengthen if !CoversBoundary -> BoundaryMissing
/// 7. Otherwise Keep -> Valid
/// </summary>
public static class Triage
{
    public static TriageDecision[] Classify(
        IEnumerable<AiTestCandidate> candidates,
        IReadOnlySet<string> allowedMembers,
        IReadOnlySet<int> buggyConstants)
    {
        // lab:begin Challenge: classify each candidate using ApiGuard, AssertionAudit, DiffGuard, and pass-rate threshold (0.80).
        // lab:give return [];
        return candidates.Select(c => Decide(c, allowedMembers, buggyConstants)).ToArray();

        static TriageDecision Decide(
            AiTestCandidate candidate,
            IReadOnlySet<string> allowed,
            IReadOnlySet<int> buggy)
        {
            if (ApiGuard.FindUnknownCalls(candidate.Snippet, allowed).Length > 0)
                return new(candidate.Id, Verdict.Reject, ReasonCode.HallucinatedApi);

            var issues = AssertionAudit.Inspect(candidate.Snippet, buggy);
            if (issues.Length > 0)
            {
                var reason = issues[0].Kind switch
                {
                    AssertionIssueKind.MissingAssertion => ReasonCode.MissingAssertion,
                    AssertionIssueKind.AlwaysPass => ReasonCode.AlwaysPass,
                    AssertionIssueKind.SelfComparison => ReasonCode.SelfComparison,
                    _ => ReasonCode.CopiedBuggyConstant
                };
                return new(candidate.Id, Verdict.Reject, reason);
            }

            if (!string.IsNullOrWhiteSpace(candidate.Diff) && DiffGuard.FindWeakenedAssertions(candidate.Diff).Length > 0)
                return new(candidate.Id, Verdict.Reject, ReasonCode.WeakenedInDiff);

            if (candidate.PassRate < 0.80) return new(candidate.Id, Verdict.Reject, ReasonCode.FlakyAcrossRuns);

            if (candidate.UsesWeakMatcher)
                return new(candidate.Id, Verdict.Strengthen, ReasonCode.WeakAssertion);

            if (!candidate.CoversBoundary)
                return new(candidate.Id, Verdict.Strengthen, ReasonCode.BoundaryMissing);

            return new(candidate.Id, Verdict.Keep, ReasonCode.Valid);
        }
        // lab:end
    }
}
