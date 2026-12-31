using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace Sill;

static class NodCli
{
    static readonly HttpClient Http = new(new SocketsHttpHandler
    {
        ConnectTimeout = TimeSpan.FromSeconds(2),
        UseProxy = false,
    })
    { Timeout = TimeSpan.FromSeconds(100) };

    public static int Run(string app)
    {
        app = app.ToLowerInvariant();
        if (app is not ("claude" or "codex" or "kiro" or "dsh" or "workbuddy")) { Drain(); return 0; }
        byte[]? body;
        try { body = ReadStdin(); }
        catch { return 0; }
        if (body is not { Length: > 0 }) return 0;
        try
        {
            if (!File.Exists(Nod.InfoPath)) return 0;
            using var info = JsonDocument.Parse(File.ReadAllText(Nod.InfoPath));
            var root = info.RootElement;
            if (!root.TryGetProperty("port", out var pv) || !pv.TryGetInt32(out int port) || port <= 0) return 0;
            if (!root.TryGetProperty("key", out var kv) || kv.ValueKind != JsonValueKind.String) return 0;
            var key = kv.GetString() ?? "";
            if (key.Length == 0) return 0;
            var url = $"http://127.0.0.1:{port}/nod?from={app}&pid={Nod.ParentOf(Environment.ProcessId)}";
            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.TryAddWithoutValidation("X-Sill-Key", key);
            req.Content = new ByteArrayContent(body);
            req.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
            using var res = Http.Send(req);
            if (res.StatusCode != HttpStatusCode.OK) return 0;
            var outBytes = res.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
            if (outBytes.Length == 0) return 0;
            using var stdout = Console.OpenStandardOutput();
            stdout.Write(outBytes, 0, outBytes.Length);
            stdout.Flush();
        }
        catch { }
        return 0;
    }

    static byte[]? ReadStdin()
    {
        using var input = Console.OpenStandardInput();
        var buf = new byte[65536];
        var keep = new MemoryStream();
        long total = 0;
        while (true)
        {
            int r = input.Read(buf, 0, buf.Length);
            if (r <= 0) break;
            total += r;
            if (total <= 1_000_000) keep.Write(buf, 0, r);
        }
        return total is > 0 and <= 1_000_000 ? keep.ToArray() : null;
    }

    static void Drain()
    {
        try
        {
            using var input = Console.OpenStandardInput();
            var buf = new byte[65536];
            while (input.Read(buf, 0, buf.Length) > 0) { }
        }
        catch { }
    }
}
