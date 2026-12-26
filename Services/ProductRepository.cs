using RedisCachingDemo.Models;

namespace RedisCachingDemo.Services;

/// <summary>
/// Simulates a slow database. Every read takes ~800 ms, which makes the
/// benefit of caching easy to see in response times.
/// </summary>
public sealed class ProductRepository
{
    private readonly List<Product> _products = new()
    {
        new(1, "Wireless Mouse", "Accessories", 1299m, 42),
        new(2, "Mechanical Keyboard", "Accessories", 4499m, 18),
        new(3, "27-inch Monitor", "Displays", 18999m, 7),
        new(4, "USB-C Docking Station", "Accessories", 7499m, 25),
        new(5, "Noise-Cancelling Headphones", "Audio", 9999m, 31)
    };

    private readonly object _lock = new();

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default)
    {
        await Task.Delay(800, ct); // simulated database latency
        lock (_lock) return _products.ToList();
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await Task.Delay(800, ct);
        lock (_lock) return _products.FirstOrDefault(p => p.Id == id);
    }

    public Product? Update(int id, ProductUpdateRequest request)
    {
        lock (_lock)
        {
            var index = _products.FindIndex(p => p.Id == id);
            if (index < 0) return null;
            var updated = _products[index] with
            {
                Name = request.Name,
                Price = request.Price,
                Stock = request.Stock
            };
            _products[index] = updated;
            return updated;
        }
    }
}
