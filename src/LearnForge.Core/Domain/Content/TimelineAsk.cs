namespace LearnForge.Core;

// A question to the timeline, the spans that answer it (counted from 0) and the answer.
public sealed record TimelineAsk(
    string Title,
    int[] Spans,
    string Answer);
