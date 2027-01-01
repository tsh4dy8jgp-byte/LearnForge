using NUnit.Framework;
using NUnit.Framework.Constraints;

public sealed class CentsConstraint(int expected, int tolerance = 0) : Constraint
{
    // lab:begin Step 2: does the value fit, and what did we expect?
    // lab:give public override ConstraintResult ApplyTo<TActual>(TActual actual) => throw new NotImplementedException();
    // lab:give public override string Description => "";
    public override ConstraintResult ApplyTo<TActual>(TActual actual) => new(this, actual, actual is int cents && Math.Abs(cents - expected) <= tolerance);
    public override string Description => $"{expected} cents, give or take {tolerance}";
    // lab:end
}

public static class CentsSyntax
{
    extension(Is)
    {
        /// <summary>Is.Cents(450) and Is.Cents(450, 2)</summary>
        public static CentsConstraint Cents(int expected, int tolerance = 0)
        {
            // lab:begin Step 3: Is.Cents
            return new CentsConstraint(expected, tolerance);
            // lab:end
        }
    }

    /// <summary>For what comes after Is.Not, Has.Count and others.</summary>
    public static CentsConstraint Cents(this ConstraintExpression expression, int expected, int tolerance = 0)
    {
        // lab:begin Step 3: the expression knows about the Not.
        return expression.Append(new CentsConstraint(expected, tolerance));
        // lab:end
    }
}
