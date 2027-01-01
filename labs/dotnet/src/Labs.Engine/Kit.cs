using System.Text.Json;

namespace Labs.Engine;

/// <summary>Where the labs are, where the learner works, and which labs exist.</summary>
public sealed class Kit
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true,
    };

    public Kit(string root, string? labs = null, string? work = null)
    {
        Root = Path.GetFullPath(root);
        LabsFolder = Path.GetFullPath(labs ?? Path.Combine(Root, "labs"));
        WorkFolder = Path.GetFullPath(work ?? Path.Combine(Root, "work"));
    }

    public string Root { get; }
    public string LabsFolder { get; }
    public string WorkFolder { get; }

    /// <summary>The kit that the running program belongs to.</summary>
    public static Kit Locate()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
            if (File.Exists(Path.Combine(folder.FullName, "Labs.slnx"))) return new Kit(folder.FullName);
        throw new LabException("The lab kit cannot find its own folder. Start it with lab from labs/dotnet.");
    }

    public string WorkOf(Lab lab) => Path.Combine(WorkFolder, lab.Name);

    public IReadOnlyList<Lab> All()
    {
        var order = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(LabsFolder, "order.json")), Json) ?? [];
        return order.Select(Load).ToArray();
    }

    public Lab Find(string name)
    {
        var names = All().Select(l => l.Name).ToArray();
        if (names.Contains(name)) return Load(name);
        var close = names.FirstOrDefault(n => n.Contains(name, StringComparison.OrdinalIgnoreCase));
        throw new LabException($"There is no lab called \"{name}\". " + (close is null ? "Run: lab list" : $"Did you mean {close}?"));
    }

    private Lab Load(string name)
    {
        var folder = Path.Combine(LabsFolder, name);
        try
        {
            var definition = JsonSerializer.Deserialize<LabDefinition>(File.ReadAllText(Path.Combine(folder, "lab.json")), Json)!;
            return new Lab(name, folder, definition);
        }
        catch (JsonException error)
        {
            throw new LabException($"The lab itself is broken: {name}/lab.json: {error.Message}");
        }
    }
}
