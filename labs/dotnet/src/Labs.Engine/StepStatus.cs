using System.Text.Json.Serialization;

namespace Labs.Engine;

[JsonConverter(typeof(JsonStringEnumConverter<StepStatus>))]
public enum StepStatus
{
    Passed,
    Missed,
    Todo,
    Skipped,
    /// <summary>Not run, because an earlier step is not done yet.</summary>
    Waiting
}
