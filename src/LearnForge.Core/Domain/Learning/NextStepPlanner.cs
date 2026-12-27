namespace LearnForge.Core;

public static class NextStepPlanner
{
    // Suggests work on the "frontier": objectives that are not yet proficient but whose prerequisites are.
    public static NextStep[] Plan(Pack pack, IReadOnlyCollection<ObjectiveMastery> mastery, IReadOnlySet<string> completedLessons,
        ReadinessResult? readiness, int limit = 3, IReadOnlySet<string>? seenFamilies = null,
        IReadOnlyCollection<StopProgress>? stops = null)
    {
        var states = mastery.ToDictionary(m => m.ObjectiveId);
        bool Proficient(string id) => states.TryGetValue(id, out var m) && m.State == MasteryState.Proficient;
        // One cross-check can't reach "proficient", so a stop also counts once it is done or tested out.
        var met = (stops ?? []).Where(s => StopEvaluator.Satisfied(s.State)).Select(s => s.ObjectiveId).ToHashSet();
        bool Met(string id) => met.Contains(id) || Proficient(id);
        // Optional objectives are never suggested; the learner chooses them.
        var available = pack.RequiredObjectives();
        var crossChecks = pack.CrossCheckObjectives();
        var needs = pack.Needs();
        var canPractice = PaperReservation.AllowsPractice(pack);
        var depths = new Dictionary<string, int>();
        // Prerequisites are validated to be acyclic, so this recursion terminates.
        int Depth(string id) => depths.TryGetValue(id, out var d) ? d
            : depths[id] = needs[id].Length == 0 ? 0 : needs[id].Max(Depth) + 1;

        // Objectives whose questions all sit in case studies cannot be practised alone; point at a session that includes them.
        string? SessionBlueprint(string objectiveId) =>
            pack.Questions.Any(q => q.ScenarioId is null && q.Kind != QuestionKind.CrossCheck && q.ObjectiveIds.Contains(objectiveId)) ? null
                : pack.Blueprints.Where(b => !PaperReservation.RequiresMock(pack, b) && b.ObjectiveIds.Contains(objectiveId))
                    .OrderBy(b => b.Size == AssessmentSize.Short ? 0 : 1).FirstOrDefault()?.Id;
        NextStepReason ReadingReason(string objectiveId) =>
            states.TryGetValue(objectiveId, out var m) && m.State != MasteryState.NotStarted ? NextStepReason.ContinueReading : NextStepReason.StartObjective;

        var steps = new List<NextStep>();
        // A completion goal is met by reading, so unread lessons come first in pack order, whatever the mastery.
        if (pack.Goal == CourseGoal.Completion)
            steps.AddRange(pack.RequiredLessons().Where(l => !completedLessons.Contains(l.Id))
                .Select(l => new NextStep(NextStepKind.ReadLesson, ReadingReason(l.ObjectiveIds[0]), l.ObjectiveIds[0], l.Id)));
        var frontier = available.Select((objective, index) => (Objective: objective, Index: index))
            .Where(x => !Met(x.Objective.Id) && needs[x.Objective.Id].All(Met))
            .OrderBy(x => Depth(x.Objective.Id)).ThenBy(x => x.Index);
        foreach (var (objective, _) in frontier)
        {
            var state = states.TryGetValue(objective.Id, out var m) ? m.State : MasteryState.NotStarted;
            var lesson = pack.Lessons.FirstOrDefault(l => l.ObjectiveIds.Contains(objective.Id) && !completedLessons.Contains(l.Id));
            if (lesson is not null)
            {
                if (!steps.Any(s => s.LessonId == lesson.Id)) steps.Add(new(NextStepKind.ReadLesson, ReadingReason(objective.Id), objective.Id, lesson.Id));
            }
            else if (crossChecks.Contains(objective.Id)) steps.Add(new(NextStepKind.TakeCrossCheck, NextStepReason.CrossCheckReady, objective.Id));
            else if (canPractice) steps.Add(new(NextStepKind.Practise, state == MasteryState.Developing ? NextStepReason.BelowProficient : NextStepReason.NeedsEvidence,
                objective.Id, BlueprintId: SessionBlueprint(objective.Id)));
        }
        if (canPractice) steps.AddRange(pack.Objectives.Where(o => states.TryGetValue(o.Id, out var m) && m.ReviewDue)
            .Select(o => new NextStep(NextStepKind.Review, NextStepReason.ReviewDue, o.Id, BlueprintId: SessionBlueprint(o.Id))));
        var mock = pack.Blueprints.FirstOrDefault(b => b.Size == AssessmentSize.Short) ?? pack.Blueprints.FirstOrDefault();
        // With the short route off only full mocks count, so point at a paper the learner has not touched yet.
        if (pack.Readiness is { ShortAttempts: 0 })
        {
            var families = pack.Questions.ToDictionary(q => q.Id, q => q.FamilyId);
            var full = pack.Blueprints.Where(b => b.Size == AssessmentSize.Full).ToArray();
            mock = full.FirstOrDefault(b => b.QuestionIds is null || seenFamilies is null || !b.QuestionIds.Any(id => seenFamilies.Contains(families[id])))
                ?? full.FirstOrDefault() ?? mock;
        }
        if (pack.Features.Assessments && mock is not null &&
            ((!canPractice && steps.Count == 0 && pack.Goal != CourseGoal.Completion &&
              (available.Any(o => !Met(o.Id)) || (pack.Goal == CourseGoal.Readiness && readiness is { Ready: false }))) ||
             (pack.Goal == CourseGoal.Readiness && readiness is { Ready: false } && available.All(o => Met(o.Id)))))
            steps.Add(new(NextStepKind.TakeMock, available.All(o => Met(o.Id))
                ? NextStepReason.ReadyForMock : NextStepReason.AssessmentAvailable, BlueprintId: mock.Id));
        return steps.Take(limit).ToArray();
    }
}
