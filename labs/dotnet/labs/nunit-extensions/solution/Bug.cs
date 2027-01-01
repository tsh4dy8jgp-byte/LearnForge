using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

// lab:begin Step 4: NUnit must find an interface here.
// lab:give [AttributeUsage(AttributeTargets.Method)]
// lab:give public sealed class BugAttribute(int number) : NUnitAttribute
// lab:give {
// lab:give     public int Number => number;
// lab:give }
[AttributeUsage(AttributeTargets.Method)]
public sealed class BugAttribute(int number) : NUnitAttribute, IApplyToTest
{
    public int Number => number;

    public void ApplyToTest(Test test)
    {
        test.Properties.Add("Bug", number);
        test.Properties.Add(PropertyNames.Category, "known-bug");
    }
}
// lab:end
