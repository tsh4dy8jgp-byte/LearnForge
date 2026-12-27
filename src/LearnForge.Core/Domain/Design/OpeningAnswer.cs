namespace LearnForge.Core;

// A question goes into something that holds a model, and an answer comes out.
public sealed record OpeningAnswer(
    string Question,
    string Outer,
    string Inner,
    string Reply,
    string Note);
