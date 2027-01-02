namespace LearnForge.Core;

public static partial class ContentEngine
{
    // Lessons are public, so a block names a question or a card by ID and never carries a key.
    private static void ValidateActivities(Pack pack, HashSet<string> cards, Action<string, string> error)
    {
        var questions = pack.Questions.DistinctBy(q => q.Id).ToDictionary(q => q.Id);
        foreach (var lesson in pack.Lessons)
        {
            foreach (var block in lesson.Blocks)
            {
                if (block.Kind != ContentBlockKind.Question && block.QuestionId is not null) error(lesson.Id, "Only question blocks have a questionId.");
                if (block.Kind != ContentBlockKind.Recall && block.CardId is not null) error(lesson.Id, "Only recall blocks have a cardId.");
                if (block.Kind == ContentBlockKind.Recall && (block.CardId is null || !cards.Contains(block.CardId)))
                    error(lesson.Id, "A recall block needs the cardId of a flashcard in this pack, such as deck/note/forward.");
                if (block.Kind != ContentBlockKind.Question) continue;
                if (block.QuestionId is null || !questions.TryGetValue(block.QuestionId, out var question)) error(lesson.Id, "A question block needs the questionId of a question in this pack.");
                else if (question.Kind == QuestionKind.CrossCheck) error(lesson.Id, "A cross-check opens from its interchange, not inside a lesson.");
                else if (question.ScenarioId is not null) error(lesson.Id, "A case-study question cannot sit inside a lesson without its scenario.");
            }
            foreach (var id in lesson.Blocks.SelectMany(b => b.Predictions()))
                if (!questions.TryGetValue(id, out var guess) || guess.Kind != QuestionKind.Single || guess.ScenarioId is not null || guess.Code is not null)
                    error(lesson.Id, "A step asks a single-choice question of this pack, without code or a scenario.");
            var activities = lesson.Blocks.Select(b => b.QuestionId ?? b.CardId).Concat(lesson.Blocks.SelectMany(b => b.Predictions())).Where(id => id is not null).ToArray();
            if (activities.Length > 20 || activities.Distinct().Count() != activities.Length) error(lesson.Id, "A lesson has at most 20 questions and cards, each once.");
        }
        // Lesson questions never appear in a composed session, so reading a lesson cannot use up an exam's fresh questions.
        var inLessons = pack.LessonQuestions();
        if (inLessons.Count > 0 && !pack.Features.Practice) error("capabilities", "Questions inside lessons require the practice capability.");
        foreach (var question in pack.Questions.Where(q => inLessons.Contains(q.Id)))
            if (pack.Questions.Any(q => q.FamilyId == question.FamilyId && !inLessons.Contains(q.Id)))
                error(question.Id, "A question inside a lesson cannot share its family with a session question.");
        foreach (var blueprint in pack.Blueprints)
            if (blueprint.QuestionIds?.Any(inLessons.Contains) == true) error(blueprint.Id, "A fixed paper cannot include a question that a lesson shows.");
    }

    private static void ValidateLab(Question q, Action<string, string> error)
    {
        if (q.Lab is not { } lab) { error(q.Id, "A case lab question needs its lab contents."); return; }
        if (string.IsNullOrWhiteSpace(lab.InputLabel) || string.IsNullOrWhiteSpace(lab.OutcomeLabel)) error(q.Id, "A lab names its input and its outcome.");
        if (lab.Outcomes.Length is < 2 or > 10 || lab.Outcomes.Any(string.IsNullOrWhiteSpace) || lab.Outcomes.Distinct().Count() != lab.Outcomes.Length)
        { error(q.Id, "A lab has 2–10 distinct outcomes."); return; }
        if (lab.Rows.Length is < 2 or > 60 || lab.Rows.Any(r => string.IsNullOrWhiteSpace(r.Input) || !lab.Outcomes.Contains(r.Outcome))
            || lab.Rows.Select(r => r.Input).Distinct().Count() != lab.Rows.Length)
        { error(q.Id, "A lab offers 2–60 distinct inputs, each with one of its outcomes."); return; }
        var rows = lab.Rows.ToDictionary(r => r.Input, r => r.Outcome);
        if (lab.Faults.Length is < 1 or > CaseLabGrader.MaxFaults || lab.Faults.Any(f => !Identifier().IsMatch(f.Id)) || lab.Faults.Select(f => f.Id).Distinct().Count() != lab.Faults.Length)
        { error(q.Id, $"A lab plants 1–{CaseLabGrader.MaxFaults} faults with distinct IDs."); return; }
        foreach (var fault in lab.Faults)
        {
            var path = $"{q.Id}.{fault.Id}";
            if (string.IsNullOrWhiteSpace(fault.Title) || string.IsNullOrWhiteSpace(fault.Feedback)) error(path, "A fault needs a title and feedback.");
            if (fault.Outcomes.Count == 0 || fault.Outcomes.Any(o => !rows.TryGetValue(o.Key, out var right) || !lab.Outcomes.Contains(o.Value) || o.Value == right))
                error(path, "A fault lists only the inputs it gets wrong, each with another known outcome.");
        }
        if (lab.MaxCases is < 1 or > 12) error(q.Id, "maxCases must be 1–12.");
        else if (CaseLabGrader.Solve(lab) is not { } solution || solution.Length > lab.MaxCases) error(q.Id, "maxCases is too low to catch every fault.");
    }

    private static void ValidateWriting(Question q, Action<string, string> error)
    {
        if (q.Writing is not { } task) { error(q.Id, "A writing question needs its writing contents."); return; }
        if (new System.Globalization.StringInfo(task.Character).LengthInTextElements != 1 || string.IsNullOrWhiteSpace(task.Character)) error(q.Id, "A writing question asks for exactly one character.");
        if (!Flashcards.Languages.Contains(task.Language)) error(q.Id, $"Unsupported writing language. Use {Flashcards.LanguageList}.");
        if (task.Reading is not null && string.IsNullOrWhiteSpace(task.Reading)) error(q.Id, "Leave reading out or give it text.");
        if (task.Strokes.Length == 0) error(q.Id, "A character needs at least one stroke.");
        else if (StrokeJudge.Validate(task.Strokes) is { } problem) error(q.Id, problem);
        else if (StrokeJudge.Judge(task.Strokes, task.Strokes).Any(d => !d.Right)) error(q.Id, "Two strokes are too alike to tell their order or direction apart.");
    }
}
