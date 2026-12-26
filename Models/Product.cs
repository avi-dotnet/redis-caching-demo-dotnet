namespace RedisCachingDemo.Models;

public sealed record Product(int Id, string Name, string Category, decimal Price, int Stock);

public sealed record ProductUpdateRequest(string Name, decimal Price, int Stock);

public sealed record CacheStats(long Hits, long Misses, double HitRatioPercent);
