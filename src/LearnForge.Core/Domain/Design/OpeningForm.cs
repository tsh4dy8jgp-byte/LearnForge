namespace LearnForge.Core;

// A sentence somebody said and the fields a machine wrote down. Doubtful fields go to a person.
public sealed record OpeningForm(
    string Before,
    string Marked,
    string After,
    OpeningField[] Fields);
