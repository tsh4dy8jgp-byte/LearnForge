namespace LearnForge.Core;

// One line of a lab or writing verdict, for example a planted fault or a stroke.
public sealed record GradeDetail(
    string Title,
    bool Right,
    string Feedback);
