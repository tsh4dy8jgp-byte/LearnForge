/// <summary>A user for tests. Two users with the same values are equal.</summary>
// lab:begin Step 3: a positional record with Name, Role and Country. Country is "NL" unless a test says otherwise.
// lab:give public sealed class TestUser(string name, string role)
// lab:give {
// lab:give     public string Name { get; set; } = name;
// lab:give     public string Role { get; set; } = role;
// lab:give }
public sealed record TestUser(string Name, string Role, string Country = "NL");
// lab:end

public static class Users
{
    public static readonly TestUser Default = new("ana", "customer");

    /// <summary>The default user as an administrator with this name. Default itself never changes.</summary>
    public static TestUser Admin(string name)
    {
        // lab:begin Step 4: make a changed copy.
        // lab:give Default.Name.ToString();
        // lab:give throw new NotImplementedException();
        return Default with { Name = name, Role = "admin" };
        // lab:end
    }
}

/// <summary>Credentials that can be written to a log. The password is part of the equality, but never of the text.</summary>
public sealed record Credentials(string User, string Password)
{
    // lab:begin Step 5: a record prints all its values. Change what it prints to: Credentials { User = ana, Password = *** }
    // lab:give
    private bool PrintMembers(System.Text.StringBuilder text)
    {
        text.Append($"User = {User}, Password = ***");
        return true;
    }
    // lab:end
}

/// <summary>An order with its lines. Two orders are equal when number and lines are equal, in the same order.</summary>
public sealed record Order(int Number, IReadOnlyList<string> Lines)
{
    // lab:begin Step 6: the generated Equals compares the two lists by reference.
    // lab:give
    public bool Equals(Order? other) => other is not null && Number == other.Number && Lines.SequenceEqual(other.Lines);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Number);
        foreach (var line in Lines) hash.Add(line);
        return hash.ToHashCode();
    }
    // lab:end
}
