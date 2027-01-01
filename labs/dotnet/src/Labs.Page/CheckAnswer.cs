using Labs.Engine;

namespace Labs.Page;

/// <summary>The same result that "lab check" prints, and the lab after it.</summary>
public sealed record CheckAnswer(LabResult Result, LabView Lab);
