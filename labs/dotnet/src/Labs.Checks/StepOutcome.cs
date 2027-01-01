using System.Text.Json.Serialization;

namespace Labs.Checks;

[JsonConverter(typeof(JsonStringEnumConverter<StepOutcome>))]
public enum StepOutcome
{
    Passed,
    Missed,
    Todo,
    Skipped
}
