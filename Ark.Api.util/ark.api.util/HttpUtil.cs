using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ark.net.util
{
    /// <summary>
    /// Simple HTTP helpers over one shared, thread-safe HttpClient.
    /// Authorization headers are set per request and never stored on the shared client. Cookies are not kept between calls.
    /// URLs are used as given: callers must not pass user-controlled URLs without validating the destination (SSRF).
    /// </summary>
    public class HttpUtil
    {
        static readonly HttpClient client = new HttpClient(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            // The client is shared by all callers: a cookie jar would send one user's session with another user's request.
            UseCookies = false
        })
        {
            // Timeouts are applied per request through RequestTimeout.
            Timeout = Timeout.InfiniteTimeSpan,
            MaxResponseContentBufferSize = 50L * 1024 * 1024
        };

        /// <summary>Timeout for each call, including reading the response. Default 30 seconds.</summary>
        public static TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(30);

        public static async Task Get(string url)
        {
            using var cts = new CancellationTokenSource(RequestTimeout);
            using HttpResponseMessage response = await SendAsync(HttpMethod.Get, url, null, null, cts.Token);
            response.EnsureSuccessStatusCode();
            await response.Content.ReadAsStringAsync(cts.Token);
        }
        public static async Task<T?> Get<T>(string url)
        {
            return await Get<T>(url, null);
        }
        /// <summary>Http Get with an optional Authorization header value (for example "Bearer &lt;token&gt;").</summary>
        public static async Task<T?> Get<T>(string url, string? token)
        {
            using var cts = new CancellationTokenSource(RequestTimeout);
            using HttpResponseMessage response = await SendAsync(HttpMethod.Get, url, null, token, cts.Token);
            response.EnsureSuccessStatusCode();
            string responseBody = await response.Content.ReadAsStringAsync(cts.Token);
            // Web options, like ReadFromJsonAsync in Post: JSON names match whatever their case.
            return JsonSerializer.Deserialize<T>(responseBody, JsonSerializerOptions.Web);
        }
        public static async Task<Tout?> Post<Tin, Tout>(string url, Tin tin)
        {
            return await Post<Tin, Tout>(url, null, tin);
        }
        /// <summary>
        /// Http Post
        /// </summary>
        /// <typeparam name="Tin"></typeparam>
        /// <typeparam name="Tout"></typeparam>
        /// <param name="url">url</param>
        /// <param name="token">Authorization header value, sent with this request only (for example "Bearer &lt;token&gt;")</param>
        /// <param name="tin">input object</param>
        /// <returns></returns>
        public static async Task<Tout?> Post<Tin, Tout>(string url, string? token, Tin tin)
        {
            using var cts = new CancellationTokenSource(RequestTimeout);
            using HttpResponseMessage response = await SendAsync(HttpMethod.Post, url, JsonContent.Create(tin), token, cts.Token);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<Tout>(cts.Token);
        }
        public static async Task<string> PostForm(string url, Dictionary<string, string> to_post)
        {
            using var cts = new CancellationTokenSource(RequestTimeout);
            using HttpResponseMessage response = await SendAsync(HttpMethod.Post, url, new FormUrlEncodedContent(to_post), null, cts.Token);
            var resp = await response.Content.ReadAsStringAsync(cts.Token);
            response.EnsureSuccessStatusCode();
            return resp;
        }

        private static async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, HttpContent? content, string? authorization, CancellationToken ct)
        {
            // TryAddWithoutValidation does not stop line breaks, which would let a token add headers of its own.
            if (authorization != null && authorization.AsSpan().IndexOfAny('\r', '\n', '\0') >= 0)
                throw new ArgumentException("The Authorization value must not contain line breaks or null characters.", nameof(authorization));

            using var request = new HttpRequestMessage(method, url) { Content = content };
            if (!string.IsNullOrEmpty(authorization))
                request.Headers.TryAddWithoutValidation("Authorization", authorization);
            return await client.SendAsync(request, ct);
        }
    }
}
