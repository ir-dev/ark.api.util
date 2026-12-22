using ark.net.util;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Ark.Api.util.Tests;

/// <summary>Runs a tiny local HTTP listener and records the Authorization header of each request.</summary>
public sealed class HttpUtilTests : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly ConcurrentQueue<(string Path, string? Auth)> _seen = new();
    private readonly string _baseUrl;

    public HttpUtilTests()
    {
        var port = FreePort();
        _baseUrl = $"http://127.0.0.1:{port}/";
        _listener.Prefixes.Add(_baseUrl);
        _listener.Start();
        _ = Task.Run(async () =>
        {
            while (_listener.IsListening)
            {
                HttpListenerContext ctx;
                try { ctx = await _listener.GetContextAsync(); } catch { return; }
                _seen.Enqueue((ctx.Request.Url!.AbsolutePath, ctx.Request.Headers["Authorization"]));
                var body = Encoding.UTF8.GetBytes("{\"ok\":true}");
                ctx.Response.ContentType = "application/json";
                ctx.Response.OutputStream.Write(body);
                ctx.Response.Close();
            }
        });
    }

    public void Dispose() => _listener.Close();

    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    private sealed record Reply(bool ok);

    [Fact]
    public async Task Token_is_sent_only_with_its_own_request()
    {
        await HttpUtil.Post<object, Reply>(_baseUrl + "with-token", "Bearer secret-1", new { a = 1 });
        await HttpUtil.Post<object, Reply>(_baseUrl + "no-token", new { a = 2 });
        await HttpUtil.Get<Reply>(_baseUrl + "get");
        await HttpUtil.PostForm(_baseUrl + "form", new Dictionary<string, string> { ["k"] = "v" });

        var byPath = _seen.ToDictionary(s => s.Path, s => s.Auth);
        Assert.Equal("Bearer secret-1", byPath["/with-token"]);
        Assert.Null(byPath["/no-token"]);
        Assert.Null(byPath["/get"]);
        Assert.Null(byPath["/form"]);
    }

    [Fact]
    public async Task Concurrent_calls_never_mix_tokens()
    {
        var tasks = Enumerable.Range(0, 40).Select(i =>
            HttpUtil.Post<object, Reply>($"{_baseUrl}user/{i}", $"Bearer user-{i}", new { i }));
        await Task.WhenAll(tasks);

        Assert.All(_seen.Where(s => s.Path.StartsWith("/user/")),
            s => Assert.Equal($"Bearer user-{s.Path.Split('/')[2]}", s.Auth));
    }
}
