using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace PropelIQ.Api.Infrastructure.Cache;

/// <summary>
/// IDistributedCache implementation that calls the Upstash Redis REST API over HTTPS (port 443).
/// Used when the binary Redis protocol port (6380) is blocked by the corporate firewall.
/// </summary>
public sealed class UpstashRestDistributedCache : IDistributedCache
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;
    private readonly string _token;
    private readonly string _prefix;

    private static readonly JsonSerializerOptions _jsonOpts = new(JsonSerializerDefaults.Web);

    public UpstashRestDistributedCache(HttpClient http, string baseUrl, string token, string prefix = "PropelIQ:")
    {
        _http = http;
        _baseUrl = baseUrl.TrimEnd('/');
        _token = token;
        _prefix = prefix;
    }

    private async Task<JsonElement> ExecuteAsync(string[] command, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _baseUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        request.Content = new StringContent(
            JsonSerializer.Serialize(command, _jsonOpts),
            Encoding.UTF8,
            "application/json");

        using var response = await _http.SendAsync(request, ct).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        return JsonDocument.Parse(body).RootElement;
    }

    private string PrefixKey(string key) => _prefix + key;

    // ── IDistributedCache sync wrappers ──────────────────────────────────────
    public byte[]? Get(string key) => GetAsync(key).GetAwaiter().GetResult();
    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
        => SetAsync(key, value, options).GetAwaiter().GetResult();
    public void Refresh(string key) => RefreshAsync(key).GetAwaiter().GetResult();
    public void Remove(string key) => RemoveAsync(key).GetAwaiter().GetResult();

    // ── IDistributedCache async implementation ───────────────────────────────
    public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
    {
        var doc = await ExecuteAsync(["GET", PrefixKey(key)], token).ConfigureAwait(false);
        if (!doc.TryGetProperty("result", out var val) || val.ValueKind == JsonValueKind.Null)
            return null;

        var str = val.GetString();
        return str is null ? null : Convert.FromBase64String(str);
    }

    public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options,
        CancellationToken token = default)
    {
        var prefixedKey = PrefixKey(key);
        var encoded = Convert.ToBase64String(value);

        int? ttlSeconds = null;
        if (options.AbsoluteExpirationRelativeToNow.HasValue)
            ttlSeconds = (int)options.AbsoluteExpirationRelativeToNow.Value.TotalSeconds;
        else if (options.AbsoluteExpiration.HasValue)
            ttlSeconds = Math.Max(1, (int)(options.AbsoluteExpiration.Value - DateTimeOffset.UtcNow).TotalSeconds);
        else if (options.SlidingExpiration.HasValue)
            ttlSeconds = (int)options.SlidingExpiration.Value.TotalSeconds;

        string[] cmd = ttlSeconds.HasValue
            ? ["SET", prefixedKey, encoded, "EX", ttlSeconds.Value.ToString()]
            : ["SET", prefixedKey, encoded];

        await ExecuteAsync(cmd, token).ConfigureAwait(false);
    }

    public Task RefreshAsync(string key, CancellationToken token = default)
        => Task.CompletedTask; // Sliding expiry refresh not supported in REST-only mode

    public async Task RemoveAsync(string key, CancellationToken token = default)
    {
        await ExecuteAsync(["DEL", PrefixKey(key)], token).ConfigureAwait(false);
    }
}
