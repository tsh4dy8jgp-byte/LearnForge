namespace Labs.Engine;

/// <summary>One helpful sentence for the compiler errors that learners meet most. The original error is always shown as well.</summary>
public static class CompileHelp
{
    private static readonly Dictionary<string, string> Sentences = new()
    {
        ["CS0019"] = "This operator does not work with the types on its two sides. Check both, or convert one of them.",
        ["CS0023"] = "This operator cannot be applied to that type. For example, ! cannot negate a Task<bool> until you await it.",
        ["CS0029"] = "The value has one type and its destination another, and C# has no automatic conversion between them.",
        ["CS0070"] = "An event can only be changed with += or -= outside its declaring class. Raise or clear it inside the publisher.",
        ["CS0103"] = "This name is not known here. Check the spelling, and whether the variable was declared in an inner block.",
        ["CS0117"] = "The type exists, but it has no static member with this name.",
        ["CS0119"] = "A type name stands where a value is expected. You may have forgotten new.",
        ["CS0120"] = "An instance member is used without an object. Create one, or make the member static.",
        ["CS0122"] = "The member exists but is private or internal, so it cannot be used from here.",
        ["CS0136"] = "This variable name is already used in an enclosing block or lambda. Pick a distinct name.",
        ["CS0161"] = "One path through this method ends without a return.",
        ["CS0165"] = "The variable may be read before it gets a value on some path.",
        ["CS0182"] = "Attribute and [TestCase] arguments must be compile-time constants (no decimal, DateTime or new). Use [TestCaseSource] instead.",
        ["CS0191"] = "A readonly field gets its value in the declaration or the constructor, and nowhere else.",
        ["CS0200"] = "This property has no setter. Set the value in the constructor, or return a changed copy.",
        ["CS0201"] = "This expression computes a value but does nothing with it. Assign it, return it, or pass it to an assertion.",
        ["CS0246"] = "The compiler does not know this type. Check the spelling and the using lines at the top.",
        ["CS0266"] = "This conversion can lose information, so C# wants you to write the cast yourself.",
        ["CS0305"] = "A generic type needs its type arguments in angle brackets.",
        ["CS0311"] = "The type argument does not meet the constraint of the generic method or class.",
        ["CS0314"] = "The type argument does not meet the constraint of the generic method or class.",
        ["CS0407"] = "The method's return type differs from what the delegate wants.",
        ["CS0411"] = "The compiler could not infer the generic type arguments. Specify them explicitly.",
        ["CS0428"] = "A method name without parentheses is the method itself, not its result.",
        ["CS0453"] = "The constraint asks for a value type that cannot be null.",
        ["CS0535"] = "The class promises an interface but does not implement all its members.",
        ["CS0737"] = "A member that implements an interface must be public.",
        ["CS0815"] = "var cannot work out a type from this value. Write the type.",
        ["CS1002"] = "A semicolon is missing at the end of this line or the one before it.",
        ["CS1003"] = "A character is missing. Look just before the place that the error names.",
        ["CS1026"] = "A closing parenthesis is missing.",
        ["CS1061"] = "The type has no such member. Check the spelling, the type of the variable and the using lines.",
        ["CS1501"] = "No version of this method takes this number of arguments.",
        ["CS1503"] = "An argument has another type than the parameter it is for.",
        ["CS1510"] = "ref and out need a variable, not a value or a property.",
        ["CS1513"] = "A closing brace is missing. Count the braces from the start of the method.",
        ["CS1612"] = "You are changing a copy of a struct. Read the whole value, change it and write it back.",
        ["CS1620"] = "This argument must be passed with ref, out or in, like the parameter.",
        ["CS1656"] = "This cannot be assigned: it is a foreach or using variable, or a method that you have to call.",
        ["CS1729"] = "No constructor takes these arguments.",
        ["CS1929"] = "This extension method or LINQ call does not accept the receiver's type. Check generic parameters and using directives.",
        ["CS1983"] = "An async method returns Task, Task<T> or void. Wrap the result type in Task<...>.",
        ["CS1988"] = "An async method cannot have ref, in or out parameters. Return a tuple instead.",
        ["CS1997"] = "An async method that returns Task has no result. Use Task<T> to return a value.",
        ["CS1998"] = "This async method never uses await, so it runs synchronously. Either await the call or return Task.CompletedTask.",
        ["CS4014"] = "This async call is not awaited, so its exceptions can be lost. Add await so failures are observed.",
        ["CS4032"] = "await works only inside a method marked async.",
        ["CS4033"] = "await works only inside a method marked async.",
        ["CS7036"] = "A required argument is missing from this call.",
        ["CS8331"] = "An in parameter is read-only, so this method cannot assign it or its fields.",
        ["CS8332"] = "An in parameter is read-only, so this method cannot assign it or its fields.",
        ["CS8600"] = "A possibly null value is being assigned to a non-nullable variable. Guard for null or mark the type nullable.",
        ["CS8602"] = "This value may be null when dereferenced. Check with is not null, ?., or assert non-null first.",
        ["CS8820"] = "A static lambda cannot capture local variables or this. Pass the value as a parameter or remove static.",
        ["CS8852"] = "An init property can be set only while the object is being created. Use with to make a changed copy.",
        ["CS9035"] = "A required member has no value. Set it in the object initializer.",
    };

    public static IReadOnlyCollection<string> Known => Sentences.Keys;

    public static string For(string id) => Sentences.GetValueOrDefault(id, "The code does not compile yet. The compiler's message below says why.");
}
