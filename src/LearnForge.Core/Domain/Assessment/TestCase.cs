namespace LearnForge.Core;

// One case a learner submits to a lab: an input and the result they expect for it.
public sealed record TestCase(
    string Input,
    string Expected);
