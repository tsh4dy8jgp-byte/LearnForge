using NUnit.Framework;

/// <summary>The pull request pipeline runs everything except the category Slow.</summary>
public class Suite
{
    public static readonly List<string> Ran = [];

    // lab:begin Step 7: put [Category("Slow")] on the two tests that wait for other systems.
    // lab:give [Test] public void Price_is_rounded() => Ran.Add("price");
    // lab:give [Test] public void Nightly_import_finishes() => Ran.Add("import"); // waits ten minutes
    // lab:give [Test] public void Mail_arrives() => Ran.Add("mail"); // waits for a mail server
    // lab:give [Test] public void Name_is_trimmed() => Ran.Add("name");
    [Test] public void Price_is_rounded() => Ran.Add("price");
    [Test, Category("Slow")] public void Nightly_import_finishes() => Ran.Add("import"); // waits ten minutes
    [Test, Category("Slow")] public void Mail_arrives() => Ran.Add("mail"); // waits for a mail server
    [Test] public void Name_is_trimmed() => Ran.Add("name");
    // lab:end
}
