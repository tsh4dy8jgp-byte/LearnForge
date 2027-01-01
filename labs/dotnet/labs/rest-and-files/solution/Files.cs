using System.Net.Http.Json;
using System.Text.Json;

public static class Files
{
    public static string SearchUri(string owner, string? tag)
    {
        // lab:begin Step 2: names can contain & and +.
        return $"/files?owner={Uri.EscapeDataString(owner)}{(tag is null ? "" : "&tag=" + Uri.EscapeDataString(tag))}";
        // lab:end
    }

    public static async Task<int> Upload(HttpClient http, string name, Stream file)
    {
        // lab:begin Step 3: a form with one file.
        // lab:give await Task.CompletedTask;
        // lab:give throw new NotImplementedException();
        using var form = new MultipartFormDataContent();
        var content = new StreamContent(file);
        content.Headers.ContentType = new("text/csv");
        form.Add(content, "file", name);
        using var response = await http.PostAsync("/files", form);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        // lab:end
    }

    public static async Task Download(HttpClient http, string address, string path)
    {
        // lab:begin Step 4: this version leaves half a file behind, and needs memory for the whole body.
        // lab:give using var response = await http.GetAsync(address, HttpCompletionOption.ResponseContentRead);
        // lab:give response.EnsureSuccessStatusCode();
        // lab:give await using var file = File.Create(path);
        // lab:give await response.Content.CopyToAsync(file);
        using var response = await http.GetAsync(address, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        var part = path + ".part";
        await using (var file = File.Create(part)) await response.Content.CopyToAsync(file);
        if (part != path) File.Move(part, path, overwrite: true);
        // lab:end
    }

    public static string SafeName(HttpResponseMessage response)
    {
        // lab:begin Step 5: never trust a path from outside.
        var header = response.Content.Headers.ContentDisposition;
        var name = (header?.FileNameStar ?? header?.FileName ?? "").Trim('"');
        var last = name.Split('/', '\\')[^1];
        return last.Length > 0 ? last : "download";
        // lab:end
    }

    /// <summary>In place of EnsureSuccessStatusCode, which says only the status.</summary>
    public static async Task Check(HttpResponseMessage response)
    {
        // lab:begin Step 6: what does the reader of a failed build need?
        // lab:give await Task.CompletedTask;
        // lab:give response.EnsureSuccessStatusCode();
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync();
        var request = response.RequestMessage!;
        throw new HttpRequestException($"{request.Method} {request.RequestUri} gave {(int)response.StatusCode}: {body[..Math.Min(200, body.Length)]}", null, response.StatusCode);
        // lab:end
    }
}
