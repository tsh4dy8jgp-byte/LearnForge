namespace Labs.Engine;

public sealed record LabResult(
    string Lab,
    string Title,
    StepResult[] Steps)
{
    public int Passed => Steps.Count(s => s.Status == StepStatus.Passed);
    public int Skipped => Steps.Count(s => s.Status == StepStatus.Skipped);
    public bool Done => Steps.Length > 0 && Passed == Steps.Length;
    public bool Failed => Steps.Any(s => s.Status is StepStatus.Missed or StepStatus.Todo);
    public StepResult? Current => Steps.FirstOrDefault(s => s.Status is StepStatus.Missed or StepStatus.Todo);
}
