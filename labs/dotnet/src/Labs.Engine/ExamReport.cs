using System.Text;

namespace Labs.Engine;

/// <summary>The result of a practical exam, with the stop to review for each step that is not done.</summary>
public static class ExamReport
{
    public static string Write(Exam exam, ExamState state, string? site = null)
    {
        site ??= Environment.GetEnvironmentVariable("LEARNFORGE_URL") ?? "http://127.0.0.1:4300";
        string Link(string stop) => $"[{stop}]({site.TrimEnd('/')}/courses/dotnet-test-automation/stops/{stop})";
        var text = new StringBuilder();
        text.AppendLine($"# {exam.Definition.Title}").AppendLine();
        text.AppendLine($"Started {state.Started.ToLocalTime():yyyy-MM-dd HH:mm}, {exam.Definition.Minutes} minutes. " +
            (state.Checked is { } last ? $"Result of the check at {last.ToLocalTime():HH:mm}." : "No check was made in time, so nothing counts as done."));
        var (done, total) = (0, 0);
        var review = new List<string>();
        foreach (var task in exam.Tasks)
        {
            var result = state.Results.FirstOrDefault(r => r.Lab == task.Name);
            text.AppendLine().AppendLine($"## {task.Definition.Title}").AppendLine().AppendLine("| Step | Result | Stop |").AppendLine("| --- | --- | --- |");
            foreach (var (step, index) in task.Definition.Steps.Select((s, i) => (s, i)))
            {
                var status = result?.Steps.FirstOrDefault(s => s.Number == index + 1)?.Status;
                var stop = step.Review ?? task.Definition.Stop;
                text.AppendLine($"| {step.Title} | {(status switch { StepStatus.Passed => "done", StepStatus.Skipped => "skipped, does not count", _ => "not done" })} | {Link(stop)} |");
                if (status != StepStatus.Skipped) total++;
                if (status == StepStatus.Passed) done++;
                else if (status != StepStatus.Skipped && !review.Contains(stop)) review.Add(stop);
            }
        }
        text.AppendLine().AppendLine($"**{done} of {total} steps done.** " + (review.Count > 0 ? $"Review first: {string.Join(", ", review.Select(Link))}." : "Nothing to review."));
        text.AppendLine().AppendLine("This is the practical part only. LearnForge scores the written part. The two are not combined into one result.");
        return text.ToString();
    }
}
