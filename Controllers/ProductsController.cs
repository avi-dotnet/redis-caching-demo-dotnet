using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RedisCachingDemo.Models;
using RedisCachingDemo.Services;

namespace RedisCachingDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController : ControllerBase
{
    private const string AllProductsKey = "products:all";
    private static string ProductKey(int id) => $"products:{id}";

    private readonly ProductRepository _repository;
    private readonly RedisCacheService _cache;

    public ProductsController(ProductRepository repository, RedisCacheService cache)
    {
        _repository = repository;
        _cache = cache;
    }

    /// <summary>First call ~800 ms (database), later calls a few ms (Redis) until the 60 s TTL expires.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        var (products, fromCache) = await _cache.GetOrSetAsync(
            AllProductsKey, () => _repository.GetAllAsync(ct));
        stopwatch.Stop();

        Response.Headers["X-Cache"] = fromCache ? "HIT" : "MISS";
        Response.Headers["X-Elapsed-Ms"] = stopwatch.ElapsedMilliseconds.ToString();
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        var (product, fromCache) = await _cache.GetOrSetAsync(
            ProductKey(id), () => _repository.GetByIdAsync(id, ct));
        stopwatch.Stop();

        if (product is null) return NotFound(new { message = $"Product {id} was not found." });
        Response.Headers["X-Cache"] = fromCache ? "HIT" : "MISS";
        Response.Headers["X-Elapsed-Ms"] = stopwatch.ElapsedMilliseconds.ToString();
        return Ok(product);
    }

    /// <summary>Update a product and invalidate its cache entries (write-through invalidation).</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] ProductUpdateRequest request)
    {
        var updated = _repository.Update(id, request);
        if (updated is null) return NotFound(new { message = $"Product {id} was not found." });

        await _cache.InvalidateAsync(ProductKey(id), AllProductsKey);
        return Ok(new { product = updated, cacheInvalidated = new[] { ProductKey(id), AllProductsKey } });
    }

    /// <summary>Side-by-side timing: direct source read vs cached read.</summary>
    [HttpGet("benchmark")]
    public async Task<IActionResult> Benchmark(CancellationToken ct)
    {
        var direct = Stopwatch.StartNew();
        await _repository.GetAllAsync(ct);
        direct.Stop();

        await _cache.GetOrSetAsync(AllProductsKey, () => _repository.GetAllAsync(ct)); // warm the cache
        var cached = Stopwatch.StartNew();
        var (_, fromCache) = await _cache.GetOrSetAsync(AllProductsKey, () => _repository.GetAllAsync(ct));
        cached.Stop();

        return Ok(new
        {
            withoutCacheMs = direct.ElapsedMilliseconds,
            withRedisCacheMs = cached.ElapsedMilliseconds,
            servedFromCache = fromCache
        });
    }
}

[ApiController]
[Route("api/cache")]
public sealed class CacheController : ControllerBase
{
    private readonly RedisCacheService _cache;

    public CacheController(RedisCacheService cache) => _cache = cache;

    [HttpGet("stats")]
    public IActionResult Stats() => Ok(_cache.GetStats());

    [HttpDelete("products")]
    public async Task<IActionResult> ClearProducts()
    {
        await _cache.InvalidateAsync("products:all");
        return Ok(new { message = "Product list cache cleared. The next request will reload from the source." });
    }
}
