namespace LearnForge.Core;

// Numeric, CodeOutput and ShortAnswer take a typed text response (Answer.Text) instead of option IDs or slots.
// CaseLab takes test cases (Answer.Cases) and Writing takes strokes (Answer.Strokes).
public enum QuestionKind
{
    Single,
    Multiple,
    Matching,
    Dropdown,
    Sequence,
    Numeric,
    CodeOutput,
    ShortAnswer,
    CrossCheck,
    CaseLab,
    Writing
}
