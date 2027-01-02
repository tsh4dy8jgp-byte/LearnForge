namespace LearnForge.Core;

public static class Grader
{
    public const int MaxResponseEntries = 100;

    public static string? Validate(Question q, Answer a)
    {
        if (a.Selected is null || a.Slots is null) return "Response collections are required.";
        if (a.Selected.Length > MaxResponseEntries || a.Slots.Count > MaxResponseEntries || a.Text?.Length > ResponseText.MaxLength) return "Response exceeds size limits.";
        if (a.Confidence is { } confidence && !Enum.IsDefined(confidence)) return "Confidence must be guessing, fairlySure or certain.";
        if (q.Kind != QuestionKind.CaseLab && a.Cases is { Length: > 0 }) return "This question does not accept test cases.";
        if (q.Kind != QuestionKind.Writing && a.Strokes is { Length: > 0 }) return "This question does not accept strokes.";
        if (q.Kind is QuestionKind.CaseLab or QuestionKind.Writing)
        {
            if (a.Selected.Length != 0 || a.Slots.Count != 0 || !string.IsNullOrEmpty(a.Text)) return "This question accepts only its own kind of response.";
            if (q.Kind == QuestionKind.Writing) return StrokeJudge.Validate(a.Strokes ?? []);
            var cases = a.Cases ?? [];
            if (cases.Length > q.Lab!.MaxCases) return $"Use at most {q.Lab.MaxCases} cases.";
            if (cases.Any(c => c is null || !q.Lab.Rows.Any(r => r.Input == c.Input) || !q.Lab.Outcomes.Contains(c.Expected))) return "Unknown input or outcome.";
            return cases.Select(c => c.Input).Distinct().Count() != cases.Length ? "Use each input once." : null;
        }
        if (q.Kind is QuestionKind.Numeric or QuestionKind.CodeOutput or QuestionKind.ShortAnswer)
            return a.Selected.Length != 0 || a.Slots.Count != 0 ? "This question accepts a typed response." : null;
        if (!string.IsNullOrEmpty(a.Text)) return "This question does not accept a typed response.";
        if (q.Kind is QuestionKind.Single or QuestionKind.Multiple or QuestionKind.Sequence)
        {
            if (a.Slots.Count != 0 || a.Selected.Distinct().Count() != a.Selected.Length || a.Selected.Any(id => !q.Options.Any(o => o.Id == id))) return "Unknown or duplicate option.";
            if (q.Kind != QuestionKind.Sequence && a.Selected.Length > q.SelectCount) return "Too many selections.";
        }
        else
        {
            if (a.Selected.Length != 0) return "This question accepts slot responses.";
            foreach (var (slotId, optionId) in a.Slots)
            {
                var slot = q.Slots.FirstOrDefault(s => s.Id == slotId);
                if (slot is null || !(q.Kind == QuestionKind.Matching ? q.Options : slot.Options).Any(o => o.Id == optionId)) return "Unknown slot or option.";
            }
            if (q.Kind == QuestionKind.Matching && !q.Reuse && a.Slots.Values.Distinct().Count() != a.Slots.Count) return "A token may only be used once.";
        }
        return null;
    }

    public static Grade Score(Question q, Answer? response)
    {
        var a = response ?? new Answer([], []);
        if (Validate(q, a) is { } error) throw new ArgumentException(error);
        int right, count;
        GradeDetail[]? details = null;
        var correct = q.Grading.Correct;
        if (q.Kind is QuestionKind.Single or QuestionKind.Multiple)
        {
            count = q.Grading.Correct.Length;
            right = a.Selected.Count(q.Grading.Correct.Contains);
        }
        else if (q.Kind == QuestionKind.Sequence)
        {
            count = q.Grading.Correct.Length;
            right = q.Grading.Correct.Where((id, i) => a.Selected.ElementAtOrDefault(i) == id).Count();
            if (q.Order is { } order) details = Lines(q, order, a.Selected);
        }
        else if (q.Kind == QuestionKind.Numeric)
        {
            count = 1;
            right = ResponseText.TryParseNumber(a.Text, out var value)
                && q.Grading.Correct.Any(key => ResponseText.TryParseNumber(key, out var target) && WithinTolerance(value, target, q.Grading.Tolerance ?? 0m)) ? 1 : 0;
        }
        else if (q.Kind == QuestionKind.CodeOutput)
        {
            count = 1;
            right = !string.IsNullOrWhiteSpace(a.Text)
                && q.Grading.Correct.Any(key => ResponseText.NormalizeOutput(key) == ResponseText.NormalizeOutput(a.Text)) ? 1 : 0;
        }
        else if (q.Kind == QuestionKind.ShortAnswer)
        {
            count = 1;
            var ignore = q.Grading.IgnoreDiacritics == true;
            right = !string.IsNullOrWhiteSpace(a.Text)
                && q.Grading.Correct.Any(key => ResponseText.NormalizeShortAnswer(key, ignore) == ResponseText.NormalizeShortAnswer(a.Text, ignore)) ? 1 : 0;
        }
        else if (q.Kind == QuestionKind.CaseLab)
        {
            (right, count, details) = CaseLabGrader.Judge(q.Lab!, a.Cases ?? []);
            correct = (CaseLabGrader.Solve(q.Lab!) ?? []).Select(c => $"{c.Input} → {c.Expected}").ToArray();
        }
        else if (q.Kind == QuestionKind.Writing)
        {
            details = StrokeJudge.Judge(q.Writing!.Strokes, a.Strokes ?? []);
            (right, count) = (details.Count(d => d.Right), details.Length);
            correct = [q.Writing.Character];
        }
        else
        {
            count = q.Slots.Length;
            right = q.Grading.Matches!.Count(pair => a.Slots.GetValueOrDefault(pair.Key) == pair.Value);
        }
        var full = right == count;
        var fraction = q.Grading.Policy == ScoringPolicy.Exact ? (full ? 1m : 0m) : (decimal)right / count;
        return new(fraction * q.Weight, q.Weight, full, correct, q.Grading.Matches, q.Explanation, details);
    }

    // The lines up to and including the first mistake. What comes after it is not judged, so the verdict never holds the order.
    private static GradeDetail[] Lines(Question q, LineOrder order, string[] selected)
    {
        var key = q.Grading.Correct;
        var right = key.TakeWhile((id, i) => selected.ElementAtOrDefault(i) == id).Count();
        var lines = key.Take(right).Select(id => new GradeDetail(q.Options.First(o => o.Id == id).Text.Trim(), true, "")).ToList();
        if (right < key.Length)
            lines.Add(order.Mistakes.GetValueOrDefault(key[right]) is { } mistake ? new(mistake.Title, false, mistake.Text) : new("Not this line yet", false, "Another line belongs here."));
        return lines.ToArray();
    }

    private static bool WithinTolerance(decimal value, decimal target, decimal tolerance)
    {
        try { return Math.Abs(value - target) <= tolerance; }
        catch (OverflowException)
        {
            // A distance outside the decimal range exceeds every supported tolerance.
            return false;
        }
    }
}
