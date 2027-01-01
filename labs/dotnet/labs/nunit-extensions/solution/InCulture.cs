using System.Globalization;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Commands;

[AttributeUsage(AttributeTargets.Method)]
public sealed class InCultureAttribute(string name) : NUnitAttribute, IWrapTestMethod
{
    public TestCommand Wrap(TestCommand command) => new Switch(command, name);

    private sealed class Switch(TestCommand inner, string name) : DelegatingTestCommand(inner)
    {
        public override TestResult Execute(TestExecutionContext context)
        {
            // lab:begin Step 5: change CultureInfo.CurrentCulture around the test, and put it back in any case.
            // lab:give _ = name;
            // lab:give return innerCommand.Execute(context);
            var before = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo(name);
            try { return innerCommand.Execute(context); }
            finally { CultureInfo.CurrentCulture = before; }
            // lab:end
        }
    }
}
