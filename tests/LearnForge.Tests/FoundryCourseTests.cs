using LearnForge.Core;
using Xunit;

namespace LearnForge.Tests;

public class FoundryCourseTests
{
    private static readonly Pack Foundry = TestApi.LoadPack("microsoft-foundry");
    private static readonly CourseDesign Design = DesignEngine.Compile(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "packs", "microsoft-foundry.design.json"))).Design!;

    [Fact] public void The_bundled_pack_compiles_without_quality_warnings()
    {
        Assert.Empty(ContentEngine.Validate(Foundry));
        Assert.Empty(ContentLinter.Lint(Foundry));
        Assert.Equal(44, Foundry.AvailableObjectives().Length);
        Assert.Empty(Foundry.PlannedStops());
    }

    [Fact] public void The_design_fits_the_pack_and_has_dark_colours()
    {
        Assert.Empty(DesignEngine.Validate(Design));
        Assert.Empty(DesignEngine.ValidateFor(Design, Foundry));
        Assert.NotNull(Design.Palette.Dark);
    }

    [Fact] public void Every_stop_has_a_guide_a_lab_and_enough_practice_for_mastery()
    {
        var inLessons = Foundry.LessonQuestions();
        Assert.All(Foundry.Objectives, stop =>
        {
            Assert.Contains(Foundry.Lessons, l => l.Id == stop.Id + "-guide");
            Assert.Contains(Foundry.Lessons, l => l.Id == stop.Id + "-lab");
            Assert.True(Foundry.Questions.Where(q => q.ObjectiveIds.Contains(stop.Id) && !inLessons.Contains(q.Id))
                .Select(q => q.FamilyId).Distinct().Count() >= 3, stop.Id);
        });
    }

    // The rules below are written independently of the pack, so a wrong or guessed row in a table fails here.
    [Fact] public void The_refund_cross_check_matches_its_rules() => Check("refund-check", (situation, choice) =>
    {
        var refunds = situation switch
        {
            "timetable" => Array.Empty<(string Reason, int Amount)>(),
            "lost-answer" => [("cancelled", 40), ("cancelled", 40)],
            "two-refunds" => [("cancelled", 40), ("delay", 30)],
            _ => [("cancelled", 400)],
        };
        var asked = choice["approval"] switch
        {
            "ask-none" => 0,
            // The repeated call belongs to the same request, so a colleague is asked once for each distinct refund.
            "ask-refund" => refunds.Distinct().Count(),
            _ => Math.Max(1, refunds.Distinct().Count()),
        };
        var paid = new Dictionary<string, int>();
        var total = 0;
        foreach (var (reason, amount) in refunds)
        {
            if (choice["limit"] == "in-tool" && amount > 40) continue;
            var pay = choice["payment"] switch { "at-once" => true, "by-reason" => !paid.ContainsKey(reason), _ => paid.Count == 0 };
            if (!pay) continue;
            paid[reason] = amount;
            total += amount;
        }
        return [asked.ToString(), total.ToString()];
    });

    [Fact] public void The_gate_cross_check_matches_its_rules() => Check("gate-check", (situation, choice) =>
    {
        var version = choice["version"] switch { "active" => 7, "newest" when situation == "draft" => 9, _ => 8 };
        // Version 8 is weak only on refunds on Thursday, and weak everywhere on Friday.
        var weakRefunds = version == 8 && situation != "good";
        var weakEverywhere = version == 8 && situation == "draft";
        var passed = choice["measure"] == "groups" ? !weakRefunds : !weakEverywhere;
        // Weak refunds do not fail on every run, so repeating finds a lucky one.
        var stopped = !passed && (choice["failure"] == "stop" || choice["failure"] == "again" && weakEverywhere);
        return ["version " + version, stopped ? "stopped" : "released"];
    });

    [Fact] public void The_model_cross_check_matches_its_rules() => Check("model-check", (situation, choice) =>
    {
        var changedAlone = choice["upgrade"] == "follow";
        return situation switch
        {
            "forgotten" => choice["upgrade"] == "fixed" ? ["none", "no answer"] : ["new", "served"],
            "night-fault" when choice["switch"] == "replace" => ["none", "no answer"],
            "night-fault" => choice["switch"] == "second" && !changedAlone ? ["old", "served"] : ["new", "faulty answers"],
            _ when changedAlone => ["new", "untested answers"],
            "weak-refunds" when choice["compare"] != "groups" => ["new", "wrong refunds"],
            _ => ["old", "served"],
        };
    });

    [Fact] public void The_rights_cross_check_matches_its_rules() => Check("rights-check", (situation, choice) =>
    {
        if (situation == "developer") return [choice["trace"] == "off" ? "times and tokens" : "the pay table"];
        var cache = new Dictionary<string, bool>();
        bool Sees(string? person, string group)
        {
            var key = choice["key"] switch { "question" => "pay", "language" => "pay/fi", _ => "pay/" + person };
            if (cache.TryGetValue(key, out var saved)) return saved;
            // The agent's own identity may read everything.
            var asAgent = choice["who"] == "agent" || choice["who"] == "fallback" && person is null;
            return cache[key] = asAgent || group == "hr";
        }
        if (situation == "second") Sees("hana", "hr");
        var seen = situation switch { "hr" => Sees("hana", "hr"), "visitor" => Sees(null, "visitor"), _ => Sees("carl", "crew") };
        return [seen ? "the pay table" : "nothing found"];
    });

    private static void Check(string id, Func<string, Dictionary<string, string>, string[]> rule)
    {
        var check = Foundry.Questions.Single(q => q.Id == id).CrossCheck!;
        Assert.All(check.Outcomes, outcome => Assert.All(outcome.Results, result =>
        {
            var expected = rule(result.SituationId, outcome.Choice);
            var row = id + ": " + string.Join(", ", outcome.Choice.Values) + " / " + result.SituationId;
            Assert.True(expected.SequenceEqual(check.Columns.Select(c => result.Cells[c])), row);
            var wanted = check.Situations.Single(s => s.Id == result.SituationId).Expected;
            Assert.True(check.Columns.All(c => wanted[c] == result.Cells[c]) == (result.Status == SituationStatus.Right), row);
        }));
    }
}
