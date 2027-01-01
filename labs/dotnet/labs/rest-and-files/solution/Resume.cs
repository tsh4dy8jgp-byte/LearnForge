using System.Net;
using System.Net.Http.Headers;

/// <summary>
/// Downloads a file, and goes on where a broken connection has stopped it.
/// - After a break, ask only for the rest (Range: bytes=N-).
/// - The file on the server may change in between. Send If-Range with the ETag of the first answer. 206 means: here is the rest. 200 means: here is everything, start again.
/// - After three further requests without a single new byte, the exception goes to the caller. New bytes set this count back to 0.
/// - Until the download is complete, no file with the final name exists.
/// </summary>
public static class Resume
{
    public static async Task Download(HttpClient http, string address, string path)
    {
        // lab:begin Challenge: fulfil the contract above.
        // lab:give await Task.CompletedTask;
        // lab:give throw new NotImplementedException();
        var part = path + ".part";
        EntityTagHeaderValue? tag = null;
        long have = 0;
        await using (var file = File.Create(part))
        {
            for (var failures = 0; ;)
            {
                var before = have;
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, address);
                    if (have > 0) { request.Headers.Range = new RangeHeaderValue(have, null); if (tag is not null) request.Headers.IfRange = new RangeConditionHeaderValue(tag); }
                    using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                    response.EnsureSuccessStatusCode();
                    if (response.StatusCode != HttpStatusCode.PartialContent) have = 0;
                    before = have;
                    tag = response.Headers.ETag;
                    file.SetLength(have);
                    file.Position = have;
                    await using var body = await response.Content.ReadAsStreamAsync();
                    var buffer = new byte[81920];
                    while (await body.ReadAsync(buffer) is var count and > 0) { await file.WriteAsync(buffer.AsMemory(0, count)); have += count; }
                    break;
                }
                catch (Exception error) when (error is IOException or HttpRequestException { StatusCode: null })
                {
                    if (have > before) failures = 0;
                    else if (++failures > 3) throw;
                }
            }
        }
        File.Move(part, path, overwrite: true);
        // lab:end
    }
}
