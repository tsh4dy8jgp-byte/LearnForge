using System.Text.RegularExpressions;

namespace Labs.Engine;

/// <summary>
/// Solutions carry markers in comments: "lab:begin TODO text", "lab:give code" and "lab:end".
/// The starter shows the TODO and the given code; the solution loses the markers.
/// </summary>
public static partial class Markers
{
    public static string Starter(string solution, string file)
    {
        var lines = new List<string>();
        bool inside = false, given = false;
        var indent = "";
        foreach (var line in Lines(solution))
        {
            if (Begin().Match(line) is { Success: true } begin)
            {
                (inside, given, indent) = (true, false, begin.Groups["indent"].Value);
                lines.Add($"{indent}{begin.Groups["open"].Value} TODO {begin.Groups["todo"].Value}{Close(begin)}");
            }
            else if (inside && Give().Match(line) is { Success: true } give)
            {
                given = true;
                lines.Add((give.Groups["indent"].Value + give.Groups["code"].Value).TrimEnd());
            }
            else if (inside && End().IsMatch(line))
            {
                if (!given && indent.Length > 0 && file.EndsWith(".cs")) lines.Add(indent + "throw new NotImplementedException();");
                inside = false;
            }
            else if (!inside) lines.Add(line);
        }
        if (inside) throw new LabException($"The lab itself is broken: {file} has a lab:begin without lab:end.");
        return string.Join("\n", lines);
    }

    public static string Solution(string solution) =>
        string.Join("\n", Lines(solution).Where(line => !Begin().IsMatch(line) && !Give().IsMatch(line) && !End().IsMatch(line)));

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');
    private static string Close(Match begin) => begin.Groups["close"].Success ? " " + begin.Groups["close"].Value : "";

    [GeneratedRegex(@"^(?<indent>\s*)(?<open>//|<!--)\s*lab:begin\s*(?<todo>.*?)\s*(?<close>-->)?\s*$")]
    private static partial Regex Begin();
    [GeneratedRegex(@"^(?<indent>\s*)(?://|<!--)\s*lab:give ?(?<code>.*?)\s*(?:-->)?\s*$")]
    private static partial Regex Give();
    [GeneratedRegex(@"^\s*(?://|<!--)\s*lab:end")]
    private static partial Regex End();
}
