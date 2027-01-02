namespace Labs.Engine;

/// <summary>A practical exam in work/exam.json. Results holds the last check that was made in time.</summary>
public sealed record ExamState(
    string Exam,
    DateTimeOffset Started,
    DateTimeOffset Deadline,
    bool Finished,
    DateTimeOffset? Checked,
    LabResult[] Results);
