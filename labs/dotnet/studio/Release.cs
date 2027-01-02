#:property PublishAot=false
// Each replay writes into a fresh temporary directory. All HTTP traffic is loopback.
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

var root = Directory.CreateTempSubdirectory("learnforge-release-").FullName;
var server = new TcpListener(IPAddress.Loopback, 0);
server.Start();
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
var token = deadline.Token;
var baseUri = new Uri($"http://127.0.0.1:{((IPEndPoint)server.LocalEndpoint).Port}/");
var hops = new List<string>();
async Task Serve()
{
    for (int i = 0; i < 3; i++)
    {
        using var client = await server.AcceptTcpClientAsync(token);
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        var target = (await reader.ReadLineAsync(token))!.Split(' ')[1];
        while (await reader.ReadLineAsync(token) is { Length: > 0 }) { }
        // Preserve repeated safe parameters. Do not store free-form request data.
        var safe = string.Join("&", target.Split('?').Last().Split('&')
            .Where(p => p is "tag=a" or "tag=b"));
        string key = target.Split('?')[0] + (safe.Length == 0 ? "" : "?" + safe);
        hops.Add(key);
        string status = i == 0 ? "302 Found\r\nLocation: /price?tag=a&tag=b&token=sample" :
            key == "/price?tag=a&tag=b" ? "200 OK" : "404 Not Found";
        string body = i == 0 ? "" : "450";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {status}\r\nConnection: close\r\nContent-Length: {body.Length}\r\n\r\n{body}"), token);
    }
}
var serving = Serve();
try
{
    using var http = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = baseUri };
    var first = await http.GetStringAsync("cart", token);
    var archive = Path.Combine(root, "capture.json");
    File.WriteAllText(archive, JsonSerializer.Serialize(hops));
    var saved = JsonSerializer.Deserialize<string[]>(File.ReadAllText(archive))!;
    if (saved.Length != 2 || saved[1] != "/price?tag=a&tag=b")
        throw new Exception("Unexpected replay destination");
    var replay = await http.GetStringAsync(saved[1], token);
    await serving;
    if (first != "450" || first != replay || !hops.SequenceEqual(new[] { "/cart", "/price?tag=a&tag=b", "/price?tag=a&tag=b" }))
        throw new Exception("Replay did not preserve safe request shape");
}
finally { server.Stop(); }

var plan = new Dictionary<string, string[]> { ["api"] = ["p", "q"], ["ui"] = ["r"] };
foreach (var fault in new[] { "control", "missing", "empty", "stale", "red", "duplicate", "broken", "coverage" })
{
    var dir = Directory.CreateDirectory(Path.Combine(root, fault)).FullName;
    foreach (var (lane, ids) in plan)
    {
        string faultHere = lane == "ui" ? fault : "control";
        if (faultHere == "missing") continue;
        var rows = faultHere switch
        {
            "empty" => Array.Empty<string>(),
            "duplicate" => new[] { "r", "r" },
            "coverage" => new[] { "x" },
            _ => ids
        };
        var doc = new XElement("run", new XAttribute("build", faultHere == "stale" ? "6" : "7"),
            rows.Select(id => new XElement("case", new XAttribute("id", id),
                new XAttribute("outcome", faultHere == "red" ? "failed" : "passed"))));
        File.WriteAllText(Path.Combine(dir, lane + ".xml"), faultHere == "broken" ? "<run>" : doc.ToString());
    }
    var result = Audit(dir, plan);
    Console.WriteLine($"{fault} → {result}");
    if (result != (fault == "control" ? "release" : fault)) throw new Exception("Incorrect gate decision");
}
Console.WriteLine(root);

static string Audit(string dir, Dictionary<string, string[]> plan)
{
    foreach (var (lane, ids) in plan)
    {
        var file = Path.Combine(dir, lane + ".xml");
        if (!File.Exists(file)) return "missing";
        XElement doc;
        try { doc = XElement.Load(file); }
        catch (System.Xml.XmlException) { return "broken"; }
        if ((string?)doc.Attribute("build") != "7") return "stale";
        var rows = doc.Elements("case").ToArray();
        if (rows.Length == 0) return "empty";
        var actual = rows.Select(r => (string?)r.Attribute("id")).ToArray();
        if (actual.Distinct().Count() != actual.Length) return "duplicate";
        if (!actual.Order().SequenceEqual(ids.Order())) return "coverage";
        if (rows.Any(r => (string?)r.Attribute("outcome") != "passed")) return "red";
    }
    return "release";
}
