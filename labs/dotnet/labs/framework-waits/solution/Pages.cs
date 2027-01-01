/// <summary>Pages say what a user does. They do not know how long anything takes.</summary>
public sealed class LoginPage(Browser browser, TimeProvider time)
{
    public async Task<OrdersPage> SignIn(string name)
    {
        // lab:begin Step 4: no pause is left in this file.
        // lab:give Thread.Sleep(500);
        // lab:give await new Element(browser, "#login", time).Click();
        // lab:give Thread.Sleep(3000);
        // lab:give return new OrdersPage(browser, time) { Title = browser.Find("#orders-title") is { Visible: true } title ? title.Text : "" };
        _ = name;
        await new Element(browser, "#login", time).Click();
        var heading = new Element(browser, "#orders-title", time);
        await heading.WaitUntilVisible();
        return new OrdersPage(browser, time) { Title = browser.Find("#orders-title")!.Text };
        // lab:end
    }
}

public sealed class OrdersPage(Browser browser, TimeProvider time)
{
    public string Title { get; init; } = "";

    /// <summary>The number of orders after the page has loaded all of them.</summary>
    public async Task<int> Rows()
    {
        // lab:begin Step 5: the first row is not the last one.
        // lab:give await new Element(browser, ".row", time).WaitUntilVisible();
        // lab:give return browser.Count(".row");
        var spinner = new Element(browser, "#spinner", time);
        await spinner.IsGone();
        return browser.Count(".row");
        // lab:end
    }
}
