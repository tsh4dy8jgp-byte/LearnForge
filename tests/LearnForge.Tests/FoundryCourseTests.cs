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
        Assert.Equal(87, Foundry.AvailableObjectives().Length);
        Assert.Empty(Foundry.PlannedStops());
    }

    [Fact] public void The_design_fits_the_pack_and_has_dark_colours()
    {
        Assert.Empty(DesignEngine.Validate(Design));
        Assert.Empty(DesignEngine.ValidateFor(Design, Foundry));
        Assert.NotNull(Design.Palette.Dark);
        Assert.Equal(DesignView.Blocks, Design.View);
    }

    [Fact] public void Four_topics_are_optional_and_nothing_required_asks_for_them()
    {
        var optional = Foundry.Objectives.Where(o => o.Optional).Select(o => o.Id).ToArray();
        Assert.Equal(["a-model-on-board", "agents-elsewhere", "preferences-and-rewards", "use-a-screen"], optional.Order());
        Assert.Equal(83, Foundry.RequiredObjectives().Length);
        // The map shows blueprints as exams, so the pack has to offer them as timed exams.
        Assert.True(Foundry.Features.Assessments);
        Assert.All(Foundry.Blueprints, b => Assert.Empty(b.ObjectiveIds.Intersect(optional)));
        Assert.All(Foundry.Needs(), n => Assert.Empty(n.Value.Intersect(optional)));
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

    [Fact] public void The_form_cross_check_matches_its_rules() => Check("form-check", (situation, choice) =>
    {
        // File, whether the items add up to the total that was read, that total, and the confidence.
        (string File, bool AddsUp, int Read, double Confidence)[] forms = situation switch
        {
            "clear" => [("a", true, 40, 0.97)],
            "smudged" => [("b", true, 90, 0.52)],
            "sure-wrong" => [("c", false, 800, 0.95)],
            _ => [("d", true, 25, 0.98), ("d", true, 25, 0.98), ("e", true, 35, 0.96)],
        };
        var done = new HashSet<string>();
        int booked = 0, toPerson = 0;
        foreach (var form in forms)
        {
            if (choice["once"] == "by-id" && done.Contains(form.File) || choice["once"] == "first-only" && done.Count > 0) continue;
            done.Add(form.File);
            var sure = choice["limit"] switch { "all" => true, "sure" => form.Confidence >= 0.90, _ => false };
            var plausible = choice["rule"] switch { "skip" => true, "sum" => form.AddsUp, _ => form.Read < 1000 };
            if (sure && plausible) booked += form.Read; else toPerson++;
        }
        return [booked.ToString(), toPerson.ToString()];
    });

    [Fact] public void The_cost_cross_check_matches_its_rules() => Check("cost-check", (situation, choice) =>
    {
        // A tuned model costs 1.70 an hour, reserved capacity ten times that, and a week has 168 hours.
        var hosting = choice["deployment"] switch { "day" => 0, "left-on" => 286, _ => 2856 };
        var everyoneBlocked = choice["brake"] == "everyone";
        return situation switch
        {
            "forgotten" => [hosting.ToString(), "8", "yes"],
            // 48 hours at 6 euros, unless something stops the loop at 50.
            "loop" => ["0", choice["brake"] == "mail" ? "288" : "50", choice["share"] != "team" || everyoneBlocked ? "no" : "yes"],
            _ => ["0", "0", everyoneBlocked ? "no" : "yes"],
        };
    });

    [Fact] public void The_app_cross_check_matches_its_rules() => Check("app-check", (situation, choice) => situation switch
    {
        "flood" => [choice["limit"] switch { "person" => "others get answers", "all" => "others are refused", _ => "others wait for minutes" }],
        "foreign" => [choice["owner"] == "pair" ? "not found" : "the text of Eva"],
        "two" => [choice["owner"] == "global" ? "two mixed talks" : "two clean talks"],
        _ => [choice["full"] switch { "later" => "a kind wait", "raise" => "an error page", _ => "nothing for minutes" }],
    });

    [Fact] public void The_code_lines_meet_and_end_at_the_counter()
    {
        var sdk = Foundry.Network!.Lines.Single(l => l.Id == "sdk").ObjectiveIds;
        var web = Foundry.Network.Lines.Single(l => l.Id == "web").ObjectiveIds;
        Assert.Equal(["test-without-azure", "guard-the-app", "package-the-desk", "open-the-counter"], sdk.Intersect(web));
        Assert.Equal("open-the-counter", sdk[^1]);
        Assert.Equal("open-the-counter", web[^1]);
    }

    [Fact] public void The_growth_lines_add_runnable_exercises()
    {
        var growth = Foundry.Network!.Lines.Where(l => l.Id is "media" or "tuning" or "enterprise" or "advanced").ToArray();
        Assert.Equal(4, growth.Length);
        Assert.All(growth, line => Assert.Equal("open-the-harbour", line.ObjectiveIds[^1]));
        Assert.All(growth.SelectMany(line => line.ObjectiveIds).Where(id => id.StartsWith("open-the-", StringComparison.Ordinal)),
            id => Assert.Contains(Foundry.Lessons, l => l.Id == id + "-exercises"));
        Assert.Equal(68, Foundry.Lessons.Count(l => l.Role == LessonRole.Exercises));
    }

    [Fact] public void The_first_wheel_helps_in_each_lab_and_offers_exercises()
    {
        var first = Foundry.Lessons.Where(l => l.Role == LessonRole.Lab && l.Blocks.Any(b => b.Title == "If you get stuck")).ToArray();
        Assert.Equal(38, first.Length);
        Assert.All(first, lab => Assert.Contains(lab.Blocks, b => b.Title == "Done when"));
        Assert.True(first.Count(lab => Foundry.Lessons.Any(l => l.Role == LessonRole.Exercises && l.ObjectiveIds.SequenceEqual(lab.ObjectiveIds))) >= 16);
    }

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
