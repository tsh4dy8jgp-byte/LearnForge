using System.Text.Json.Nodes;
using LearnForge.Core;
using Xunit;

namespace LearnForge.Tests;

public class NetworkCourseTests
{
    private static readonly Pack Data = TestApi.LoadPack("data-engineering");
    // The same map as a reading course: one short lesson per stop, finished by reading.
    private static readonly Pack Reading = Data with { Goal = CourseGoal.Completion, Questions = [Data.Questions[0]], Blueprints = [],
        Lessons = Data.Lessons.Where(l => l.Id.EndsWith("-overview")).ToArray() };
    private static readonly HashSet<string> None = [];
    // The learner in the design: two interchanges passed, with Pipelines and Quality still to finish.
    private static readonly HashSet<string> Example =
        ["files-and-types", "functions", "filtering", "joins-merges", "clean-a-messy-export", "calling-an-api", "entities", "grain", "build-a-star-schema", "schedules", "profiling"];

    private static string[] Errors(Pack pack) => ContentEngine.Validate(pack).Select(d => d.Message).ToArray();
    private static Pack WithLines(Func<NetworkLine, NetworkLine> change) => Data with { Network = new(Data.Network!.Lines.Select(change).ToArray()) };
    private static Pack WithCheck(Func<CrossCheck, CrossCheck> change) => Data with { Questions = [Data.Questions[0] with { CrossCheck = change(Data.Questions[0].CrossCheck!) }] };
    private static StopProgress[] Stops(Pack pack, HashSet<string> lessons, HashSet<string> passed, params MasteryEvidence[] evidence) =>
        StopEvaluator.Evaluate(pack, MasteryEvaluator.Evaluate(pack.Objectives, evidence, new(), DateTime.UtcNow), lessons, passed, evidence);
    private static StopState State(StopProgress[] stops, string id) => stops.Single(s => s.ObjectiveId == id).State;

    [Fact] public void The_bundled_pack_opens_the_foundations_and_azure_and_plans_two_cloud_lines()
    {
        Assert.Empty(Errors(Data));
        Assert.Empty(ContentLinter.Lint(Data));
        Assert.Equal(65, Data.AvailableObjectives().Length);
        Assert.Equal(["aws", "google-cloud"], Data.Network!.Lines.Where(l => l.Planned).Select(l => l.Id));
        Assert.All(Data.Network.Lines.Where(l => l.Planned), l => Assert.Equal("ship-a-platform", l.ObjectiveIds[0]));
        Assert.DoesNotContain("ship-a-platform", Data.PlannedStops());
        Assert.Equal(8, Data.PlannedStops().Count);
    }

    [Theory]
    [InlineData("reasoning-foundations")]
    [InlineData("evidence-lab")]
    [InlineData("recall-foundations")]
    public void A_pack_without_a_network_gains_no_new_properties(string id)
    {
        var json = Json.Write(TestApi.LoadPack(id));
        foreach (var name in new[] { "network", "minutes\": null", "crossCheck", "summary\": null", "planned" })
            Assert.DoesNotContain('"' + name + (name.EndsWith("null") ? "" : "\""), json);
    }

    [Fact] public void Example_routes_match_the_design()
    {
        var bad = RoutePlanner.Plan(Reading, "stop-a-bad-load", Example);
        Assert.Equal((5, 1), (bad.Stops, bad.Changes));
        Assert.Equal(["pipelines", "quality"], bad.Legs.Select(l => l.LineId));
        Assert.Equal(["dependencies", "backfills", "a-load-you-can-rerun"], bad.Legs[0].ObjectiveIds);
        Assert.Equal(5 * 5 + 15, bad.Minutes);
        var platform = RoutePlanner.Plan(Reading, "ship-a-platform", Example);
        Assert.Equal((20, 8), (platform.Stops, platform.Changes));
        Assert.Equal(Json.Write(platform), Json.Write(RoutePlanner.Plan(Reading, "ship-a-platform", Example)));
    }

    [Fact] public void An_optional_stop_opens_with_its_neighbours_and_holds_nothing_up()
    {
        var pack = Reading with { Objectives = Reading.Objectives.Select(o => o.Id == "backfills" ? o with { Optional = true } : o).ToArray() };
        var route = RoutePlanner.Plan(pack, "stop-a-bad-load", Example);
        Assert.Equal(4, route.Stops);
        Assert.DoesNotContain("backfills", route.Legs.SelectMany(l => l.ObjectiveIds));
        var lessons = Reading.Lessons.Where(l => l.ObjectiveIds.Any(id => Example.Contains(id) || id == "dependencies")).Select(l => l.Id).ToHashSet();
        Assert.Equal(StopState.Ahead, State(Stops(Reading, lessons, None), "a-load-you-can-rerun"));
        var stops = Stops(pack, lessons, None);
        Assert.Equal((StopState.Open, StopState.Open), (State(stops, "backfills"), State(stops, "a-load-you-can-rerun")));
    }

    [Fact] public void Every_available_stop_has_a_route_that_respects_prerequisites()
    {
        foreach (var target in Data.AvailableObjectives())
        {
            var seen = new HashSet<string>();
            foreach (var id in RoutePlanner.Plan(Data, target.Id, None).Legs.SelectMany(l => l.ObjectiveIds))
            {
                Assert.All(Data.Objectives.Single(o => o.Id == id).Prerequisites, p => Assert.Contains(p, seen));
                Assert.True(seen.Add(id));
            }
            Assert.Contains(target.Id, seen);
        }
    }

    [Fact] public void Minutes_are_unknown_when_one_estimate_is_missing()
    {
        var pack = Data with { Lessons = Data.Lessons.Select(l => l.ObjectiveIds[0] == "backfills" ? l with { Minutes = null } : l).ToArray() };
        Assert.Null(RoutePlanner.Plan(pack, "stop-a-bad-load", Example).Minutes);
        Assert.NotNull(RoutePlanner.Plan(pack, "functions", None).Minutes);
        Assert.Empty(RoutePlanner.Plan(pack, "functions", Example).Legs);
    }

    [Fact] public void Reading_finishes_a_stop_but_never_replaces_its_cross_check()
    {
        var stops = Stops(Reading, ["files-and-types-overview", "a-load-you-can-rerun-overview"], None);
        Assert.Equal(StopState.Done, State(stops, "files-and-types"));
        Assert.Equal(StopState.Open, State(stops, "functions"));
        Assert.Equal(StopState.Ahead, State(stops, "a-load-you-can-rerun"));
        Assert.Equal(StopState.Planned, State(stops, "aws-storage"));
        Assert.Equal(StopState.Ahead, State(Stops(Reading with { Goal = CourseGoal.Mastery }, ["files-and-types-overview"], None), "functions"));
    }

    [Fact] public void Passing_an_interchange_early_tests_out_of_what_is_behind_it_and_opens_what_follows()
    {
        var stops = Stops(Reading, ["files-and-types-overview"], ["a-load-you-can-rerun"]);
        Assert.Equal(StopState.Done, State(stops, "a-load-you-can-rerun"));
        Assert.Equal(StopState.Done, State(stops, "files-and-types"));
        Assert.Equal(StopState.TestedOut, State(stops, "schedules"));
        Assert.Equal(StopState.Open, State(stops, "testing-code"));
        Assert.Equal(StopState.Open, State(stops, "window-functions"));
        Assert.Equal(StopState.Open, State(stops, "profiling"));
        Assert.Equal(2, stops.Single(s => s.ObjectiveId == "stop-a-bad-load").StopsAway);
    }

    [Fact] public void A_wrong_latest_answer_marks_a_detour()
    {
        MasteryEvidence At(int order, bool right) => new(order, "f" + order, ["joins-merges"], right, false, DateTime.UtcNow.AddMinutes(order));
        Assert.True(Stops(Data, None, None, At(1, true), At(2, false)).Single(s => s.ObjectiveId == "joins-merges").Detour);
        Assert.False(Stops(Data, None, None, At(1, false), At(2, true)).Single(s => s.ObjectiveId == "joins-merges").Detour);
    }

    [Fact] public void Next_steps_offer_the_cross_check_and_nothing_planned()
    {
        var all = Reading.Lessons.Select(l => l.Id).ToHashSet();
        NextStep[] Plan(HashSet<string> passed) => NextStepPlanner.Plan(Reading, MasteryEvaluator.Evaluate(Reading.Objectives, [], new(), DateTime.UtcNow), all, null, stops: Stops(Reading, all, passed));
        Assert.Equal([new NextStep(NextStepKind.TakeCrossCheck, NextStepReason.CrossCheckReady, "a-load-you-can-rerun")], Plan(None));
        Assert.Empty(Plan(["a-load-you-can-rerun"]));
    }

    [Fact] public void Network_mistakes_are_reported()
    {
        void Has(string text, Pack pack) => Assert.Contains(Errors(pack), m => m.Contains(text));
        Has("2–14 lines", Data with { Network = new([Data.Network!.Lines[0]]) });
        Has("2–14 lines", Data with { Network = new([.. Data.Network.Lines, .. Data.Network.Lines.Take(3)]) });
        Has("on at least one line", Data with { Network = new(Data.Network.Lines.Skip(1).ToArray()) });
        Has("1–3 characters and is unique", WithLines(l => l with { Code = "XX" }));
        Has("Invalid or duplicate line ID", WithLines(l => l with { Id = "same" }));
        Has("each at most once", WithLines(l => l with { ObjectiveIds = [.. l.ObjectiveIds, l.ObjectiveIds[0]] }));
        Has("must be one of its direct or indirect prerequisites", WithLines(l => l.Id == "sql" ? l with { ObjectiveIds = l.ObjectiveIds.Reverse().ToArray() } : l));
        Has("At least one line must be available", WithLines(l => l with { Planned = true }));
        Has("cannot have content yet", WithLines(l => l.Id == "streaming" ? l with { Planned = true } : l));
        Has("cannot depend on a planned one", Data with { Objectives = Data.Objectives.Select(o => o.Id == "topics" ? o with { Prerequisites = ["profiling", "aws-storage"] } : o).ToArray() });
        // Opening a planned line needs its lessons first.
        Has("no teaching lesson", WithLines(l => l with { Planned = false }));
    }

    [Fact] public void A_sparse_network_is_a_warning_only()
    {
        var pack = WithLines(l => l.Id is "python" or "sql" ? l : l with { Planned = true });
        Assert.Contains(ContentLinter.Lint(pack), w => w.Code == "LF214");
    }

    [Fact] public void Cross_check_tables_must_be_complete_and_unambiguous()
    {
        void Has(string text, Pack pack) => Assert.Contains(Errors(pack), m => m.Contains(text));
        Has("cover all 27", WithCheck(c => c with { Outcomes = c.Outcomes[1..] }));
        Has("same combination", WithCheck(c => c with { Outcomes = [.. c.Outcomes, c.Outcomes[0]] }));
        Has("Every option needs feedback", WithCheck(c => c with { Parts = [c.Parts[0] with { Feedback = [] }, .. c.Parts[1..]] }));
        Has("exactly one for each slot", WithCheck(c => c with { Parts = c.Parts[1..] }));
        Has("one result for every situation", WithCheck(c => c with { Outcomes = c.Outcomes.Select(o => o with { Results = o.Results[1..] }).ToArray() }));
        SituationResult Right(SituationResult r) => r with { Status = SituationStatus.Right };
        Has("Only the combination in the key", WithCheck(c => c with { Outcomes = c.Outcomes.Select(o => o with { Results = o.Results.Select(Right).ToArray() }).ToArray() }));
        Has("must be right in every situation", WithCheck(c => c with { Outcomes = c.Outcomes.Select(o => o with { Results = o.Results.Select(r => r with { Status = SituationStatus.Wrong }).ToArray() }).ToArray() }));
        Has("Only cross-check questions", Data with { Questions = [Data.Questions[0] with { Kind = QuestionKind.Dropdown }] });
        var paper = new Blueprint("p", "P", 1, 5, AssessmentSize.Short, ["a-load-you-can-rerun"], [QuestionKind.CrossCheck]);
        Has("Blueprints cannot include cross-checks", Data with { Blueprints = [paper] });
    }

    [Fact] public void Delivery_never_carries_outcomes_or_feedback()
    {
        var json = Json.Write(DeliveryQuestion.From(Data.Questions[0]));
        Assert.Contains("situations", json);
        foreach (var secret in new[] { "outcomes", "feedback", "matches", "explanation", "adds the same three orders" }) Assert.DoesNotContain(secret, json);
    }

    [Fact] public void A_mastery_pack_with_a_cross_check_compiles_without_three_families_for_it()
    {
        var pack = Data with { Questions = [Data.Questions[0]] };
        Assert.DoesNotContain(ContentEngine.Validate(pack), d => d.Path == "a-load-you-can-rerun");
        Assert.Contains(ContentEngine.Validate(pack), d => d.Path == "functions" && d.Message.Contains("mastery goal"));
    }

    [Fact] public void A_compiled_pack_can_be_written_as_source_again()
    {
        Assert.Contains("{{ ds }}", Json.Write(Data));
        var again = ContentEngine.Compile(ContentEngine.ToSource(Data));
        Assert.Equal(Json.Write(Data), Json.Write(again.Pack));
    }

    [Fact] public void Escaped_braces_survive_templates()
    {
        var node = JsonNode.Parse(Json.Write(TestApi.LoadPack("reasoning-foundations")))!.AsObject();
        node["description"] = "Runs for \\{{ ds }} of {{name}}";
        node["title"] = "\\{{ ds }}";
        var source = new JsonObject
        {
            ["templates"] = new JsonObject { ["t"] = node },
            ["pack"] = new JsonObject { ["$use"] = "t", ["values"] = new JsonObject { ["name"] = "Monday" } }
        };
        var compiled = ContentEngine.Compile(source.ToJsonString());
        Assert.True(compiled.Success, string.Join("; ", compiled.Diagnostics.Select(d => d.Message)));
        Assert.Equal("Runs for {{ ds }} of Monday", compiled.Pack!.Description);
        Assert.Equal("{{ ds }}", compiled.Pack.Title);
    }
}
