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
    private readonly ConcurrentQueue<(string Path, string? Auth, string? Cookie, string? Injected)> _seen = new();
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
                _seen.Enqueue((ctx.Request.Url!.AbsolutePath, ctx.Request.Headers["Authorization"],
                    ctx.Request.Headers["Cookie"], ctx.Request.Headers["X-Injected"]));
                if (ctx.Request.Url.AbsolutePath == "/login")
                    ctx.Response.Headers["Set-Cookie"] = "session=user-a; Path=/";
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
    private sealed record PascalCaseReply(bool Ok);

    [Fact]
    public async Task Json_names_match_whatever_their_case()
    {
        // The listener answers {"ok":true}.
        Assert.True((await HttpUtil.Post<object, PascalCaseReply>(_baseUrl + "post", new { a = 1 }))!.Ok);
        Assert.True((await HttpUtil.Get<PascalCaseReply>(_baseUrl + "get"))!.Ok);
        Assert.True((await HttpUtil.Get<Reply>(_baseUrl + "get"))!.ok);
    }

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
    public async Task Cookies_from_one_call_are_not_sent_with_the_next()
    {
        await HttpUtil.Get<Reply>(_baseUrl + "login", "Bearer user-a");
        await HttpUtil.Get<Reply>(_baseUrl + "me", "Bearer user-b");

        Assert.Null(_seen.Single(s => s.Path == "/me").Cookie);
    }

    [Theory]
    [InlineData("Bearer x\r\nX-Injected: 1")]
    [InlineData("Bearer x\nX-Injected: 1")]
    [InlineData("Bearer x\rX-Injected: 1")]
    [InlineData("Bearer x\0")]
    public async Task Token_with_a_line_break_is_refused_and_nothing_is_sent(string token)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => HttpUtil.Get<Reply>(_baseUrl + "get", token));
        await Assert.ThrowsAsync<ArgumentException>(() => HttpUtil.Post<object, Reply>(_baseUrl + "post", token, new { a = 1 }));

        Assert.Empty(_seen);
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
