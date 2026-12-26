using System.Text.Json;
using RedisCachingDemo.Models;
using StackExchange.Redis;

namespace RedisCachingDemo.Services;

/// <summary>
/// Cache-aside pattern on Redis:
/// 1. Read from Redis. On a hit, return immediately.
/// 2. On a miss, load from the (slow) source, store in Redis with a TTL, return.
/// Writes invalidate the affected keys so stale data is never served after an update.
/// </summary>
public sealed class RedisCacheService
{
    private readonly IDatabase _db;
    private readonly ILogger<RedisCacheService> _logger;
    private long _hits;
    private long _misses;

    public static readonly TimeSpan DefaultTtl = TimeSpan.FromSeconds(60);

    public RedisCacheService(IConnectionMultiplexer redis, ILogger<RedisCacheService> logger)
    {
        _db = redis.GetDatabase();
        _logger = logger;
    }

    public async Task<(T? Value, bool FromCache)> GetOrSetAsync<T>(
        string key, Func<Task<T?>> factory, TimeSpan? ttl = null)
    {
        try
        {
            var cached = await _db.StringGetAsync(key);
            if (cached.HasValue)
            {
                Interlocked.Increment(ref _hits);
                return (JsonSerializer.Deserialize<T>(cached!), true);
            }
        }
        catch (RedisException ex)
        {
            // Cache failures must never break the request: fall through to the source.
            _logger.LogWarning(ex, "Redis read failed for {Key}; falling back to source.", key);
        }

        Interlocked.Increment(ref _misses);
        var value = await factory();
        if (value is not null)
        {
            try
            {
                await _db.StringSetAsync(key, JsonSerializer.Serialize(value), ttl ?? DefaultTtl);
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis write failed for {Key}.", key);
            }
        }
        return (value, false);
    }

    public async Task InvalidateAsync(params string[] keys)
    {
        try
        {
            await _db.KeyDeleteAsync(keys.Select(k => (RedisKey)k).ToArray());
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis invalidation failed for {Keys}.", string.Join(", ", keys));
        }
    }

    public CacheStats GetStats()
    {
        var hits = Interlocked.Read(ref _hits);
        var misses = Interlocked.Read(ref _misses);
        var total = hits + misses;
        return new CacheStats(hits, misses, total == 0 ? 0 : Math.Round(100.0 * hits / total, 1));
    }
}
