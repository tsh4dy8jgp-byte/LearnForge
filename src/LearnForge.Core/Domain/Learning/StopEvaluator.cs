namespace LearnForge.Core;

// Works out each stop's state on read, next to mastery. Nothing is stored.
public static class StopEvaluator
{
    public static bool Satisfied(StopState state) => state is StopState.Done or StopState.TestedOut;

    // passedChecks holds objectives whose whole cross-check was answered correctly at least once.
    public static StopProgress[] Evaluate(Pack pack, IReadOnlyCollection<ObjectiveMastery> mastery, IReadOnlySet<string> completedLessons,
        IReadOnlySet<string> passedChecks, IReadOnlyCollection<MasteryEvidence> evidence)
    {
        var proficient = mastery.Where(m => m.State == MasteryState.Proficient).Select(m => m.ObjectiveId).ToHashSet();
        var checks = pack.CrossCheckObjectives();
        var planned = pack.PlannedStops();
        var byId = pack.Objectives.ToDictionary(o => o.Id);
        bool Done(string id)
        {
            if (planned.Contains(id)) return false;
            if (passedChecks.Contains(id) || proficient.Contains(id)) return true;
            // Reading alone finishes a stop only in a completion pack, and never replaces a cross-check.
            if (pack.Goal != CourseGoal.Completion || checks.Contains(id)) return false;
            var lessons = pack.Lessons.Where(l => l.ObjectiveIds.Contains(id)).ToArray();
            return lessons.Length > 0 && lessons.All(l => completedLessons.Contains(l.Id));
        }
        var done = pack.Objectives.Select(o => o.Id).Where(Done).ToHashSet();
        var testedOut = new HashSet<string>();
        void Before(string id)
        {
            foreach (var prerequisite in byId[id].Prerequisites)
                if (testedOut.Add(prerequisite)) Before(prerequisite);
        }
        foreach (var id in passedChecks.Where(byId.ContainsKey)) Before(id);
        testedOut.ExceptWith(done);
        bool Met(string id) => done.Contains(id) || testedOut.Contains(id);
        var latest = byId.Keys.ToDictionary(id => id, id => evidence.Where(e => e.ObjectiveIds.Contains(id))
            .OrderByDescending(e => e.At).ThenByDescending(e => e.Order).FirstOrDefault());
        return pack.Objectives.Select(o => new StopProgress(o.Id,
            planned.Contains(o.Id) ? StopState.Planned
                : done.Contains(o.Id) ? StopState.Done
                : testedOut.Contains(o.Id) ? StopState.TestedOut
                : o.Prerequisites.All(Met) ? StopState.Open : StopState.Ahead,
            latest[o.Id] is { FullyCorrect: false },
            Met(o.Id) ? 0 : RoutePlanner.Needed(pack, o.Id, Met).Count - 1)).ToArray();
    }
}
