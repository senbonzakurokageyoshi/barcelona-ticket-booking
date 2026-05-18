using System.Text.Json;
using CatalogService.Application.Interfaces;
using StackExchange.Redis;

namespace CatalogService.Infrastructure;

/// <summary>Redis-backed implementation of <see cref="ICacheService"/> using StackExchange.Redis.</summary>
public class RedisCacheService : ICacheService
{
    private readonly IDatabase _db;
    private readonly IServer _server;

    public RedisCacheService(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
        // Get the first available server for SCAN operations
        _server = redis.GetServers().First(s => s.IsConnected);
    }

    /// <inheritdoc/>
    public async Task<T?> GetAsync<T>(string key)
    {
        var value = await _db.StringGetAsync(key);
        if (value.IsNullOrEmpty)
            return default;

        return JsonSerializer.Deserialize<T>(value!);
    }

    /// <inheritdoc/>
    public async Task SetAsync<T>(string key, T value, TimeSpan ttl)
    {
        var json = JsonSerializer.Serialize(value);
        await _db.StringSetAsync(key, json, ttl);
    }

    /// <inheritdoc/>
    public async Task RemoveAsync(string key) =>
        await _db.KeyDeleteAsync(key);

    /// <inheritdoc/>
    public async Task RemoveByPatternAsync(string pattern)
    {
        var keys = _server.Keys(pattern: pattern).ToArray();
        if (keys.Length > 0)
            await _db.KeyDeleteAsync(keys);
    }
}
