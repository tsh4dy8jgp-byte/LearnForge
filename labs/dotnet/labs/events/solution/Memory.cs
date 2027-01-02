// lab:begin Step 8, from memory: a class Signal with an event Raised and a method Raise(text). It works without subscribers too.
public sealed class Signal
{
    public event EventHandler<string>? Raised;
    public void Raise(string text) => Raised?.Invoke(this, text);
}
// lab:end
