/// <summary>Stands for a real browser, and runs on the clock of the test. You do not have to change this file.</summary>
public sealed class StaleElementException() : Exception("The page has drawn this element again.");

public sealed class Handle(Func<bool> visible, Func<bool> enabled, string text, Action click)
{
    public bool Visible => visible();
    public bool Enabled => enabled();
    public string Text => text;
    public void Click() => click();
}

public sealed class Browser(TimeProvider time)
{
    private sealed record Item(string Selector, double Visible, double Enabled, double Gone, string Text) { public int Redraws; }
    private readonly List<Item> items = [];
    private readonly long start = time.GetTimestamp();
    private double Now => time.GetElapsedTime(start).TotalSeconds;
    public List<string> Clicks { get; } = [];

    /// <summary>Plans an element. The numbers are seconds from the start.</summary>
    public void Show(string selector, double visibleAfter = 0, double enabledAfter = 0, double goneAfter = double.MaxValue, int redraws = 0, string text = "") =>
        items.Add(new(selector, visibleAfter, enabledAfter, goneAfter, text) { Redraws = redraws });

    /// <summary>The element as it is now, or null. Nothing waits here.</summary>
    public Handle? Find(string selector) => items.Where(i => i.Selector == selector && Now < i.Gone).Select(ToHandle).FirstOrDefault();

    public int Count(string selector) => items.Count(i => i.Selector == selector && Now >= i.Visible && Now < i.Gone);

    private Handle ToHandle(Item item) => new(() => Now >= item.Visible, () => Now >= Math.Max(item.Visible, item.Enabled), item.Text, () =>
    {
        if (Now >= item.Visible && item.Redraws-- > 0) throw new StaleElementException();
        if (Now >= Math.Max(item.Visible, item.Enabled)) Clicks.Add(item.Selector);      // a click on a disabled button does nothing, as in a real page
    });
}
