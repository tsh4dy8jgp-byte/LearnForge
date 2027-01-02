/// <summary>
/// Wraps every test step in the same extra behaviour: logging, timing, screenshots.
/// - Use(wrapper) adds a wrapper and returns the pipeline, so calls can be chained.
/// - A wrapper is a Action&lt;string, Action&gt;. It gets the name of the step and an action that runs the rest.
/// - Run(name, step) runs the step inside all wrappers. The wrapper that was added first is the outermost.
/// - A wrapper that does not call the rest skips the step and the wrappers inside it.
/// - Exceptions travel outwards through the wrappers, so each can react to them.
/// - Adding a wrapper during a run affects only later runs.
/// </summary>
public sealed class StepPipeline
{
    // lab:begin Challenge: write Use and Run.
    // lab:give
    private readonly List<Action<string, Action>> wrappers = [];

    public StepPipeline Use(Action<string, Action> wrapper)
    {
        wrappers.Add(wrapper);
        return this;
    }

    public void Run(string name, Action step)
    {
        var all = step;
        foreach (var wrapper in wrappers.AsEnumerable().Reverse().ToArray())
        {
            var inner = all;
            all = () => wrapper(name, inner);
        }
        all();
    }
    // lab:end
}
