# Redis Caching Demo — ASP.NET Core Web API

A small, production-style demo of **Redis distributed caching** in ASP.NET Core (.NET 8), by [Abhishek Rana](https://github.com/avi-dotnet) — Senior Full Stack .NET Developer with 7+ years of experience.

The product data source is deliberately slow (about 800 ms per read, simulating a busy database). With Redis cache-aside in front of it, repeat requests return in a few milliseconds.

## What this demo shows

- **Cache-aside pattern** — read from Redis first; on a miss, load from the source and populate the cache.
- **TTL (time to live)** — entries expire after 60 seconds, so data can never stay stale for long.
- **Cache invalidation on write** — updating a product deletes its cache entries, so the next read is always fresh.
- **Graceful fallback** — if Redis is unavailable, requests still succeed from the source; cache errors are logged, never thrown to the client.
- **Observable results** — `X-Cache: HIT/MISS` and `X-Elapsed-Ms` response headers, a benchmark endpoint, and hit/miss statistics.
- **Correct client usage** — a single shared `IConnectionMultiplexer` (thread-safe and designed to be reused), JSON serialization, namespaced keys (`products:all`, `products:{id}`).

## Architecture

```text
Client
  │
  ▼
ASP.NET Core Web API ──► RedisCacheService ──► Redis (cache-aside, 60 s TTL)
  │                            │ miss
  │                            ▼
  └──────────────────► ProductRepository (simulated slow database, ~800 ms)
```

## How to run

Prerequisites: .NET 8 SDK and Docker (for Redis), or any local Redis on port 6379.

```bash
# 1. Start Redis
docker compose up -d

# 2. Run the API
dotnet run
```

Then open Swagger at `http://localhost:5000/swagger` (the exact port is printed on startup), or call the endpoints directly:

```bash
curl -i http://localhost:5000/api/products        # first call: X-Cache MISS, ~800 ms
curl -i http://localhost:5000/api/products        # second call: X-Cache HIT, a few ms
curl http://localhost:5000/api/products/benchmark # side-by-side timing
curl http://localhost:5000/api/cache/stats        # hits, misses, hit ratio
```

## Endpoints

| Method | Route | Description |
| --- | --- | --- |
| GET | `/api/products` | Product list (cached, 60 s TTL) |
| GET | `/api/products/{id}` | Single product (cached per id) |
| PUT | `/api/products/{id}` | Update a product and invalidate its cache entries |
| GET | `/api/products/benchmark` | Direct vs cached response time |
| GET | `/api/cache/stats` | Cache hit/miss statistics |
| DELETE | `/api/cache/products` | Manually clear the product list cache |

## Configuration

The Redis connection string lives in `appsettings.json` (`ConnectionStrings:Redis`, default `localhost:6379`). In production, supply it through environment variables or a secret store — never commit real credentials.

## Why Redis for this?

Redis is the right choice when several API instances must share one cache, when cached data should survive an application restart, or when you need rich data structures and atomic operations. For a single-instance app with small, short-lived data, .NET's built-in memory cache is simpler — see the companion project [dotnet-memory-cache-demo](https://github.com/avi-dotnet/dotnet-memory-cache-demo).

## Author

**Abhishek Rana** — Senior Full Stack .NET Developer (C#, ASP.NET Core, Angular, SQL Server, Redis, SignalR, RabbitMQ).
GitHub: [github.com/avi-dotnet](https://github.com/avi-dotnet) · LinkedIn: [abhishek-rana-85bb8a18a](https://www.linkedin.com/in/abhishek-rana-85bb8a18a)
