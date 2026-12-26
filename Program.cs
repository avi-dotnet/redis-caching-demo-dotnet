using RedisCachingDemo.Services;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Redis Caching Demo API", Version = "v1" });
});

// Simulated slow data source (stands in for a database).
builder.Services.AddSingleton<ProductRepository>();

// Redis: one multiplexer for the whole application (thread-safe, designed to be shared).
var redisConnection = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(new ConfigurationOptions
    {
        EndPoints = { redisConnection },
        AbortOnConnectFail = false, // API still starts if Redis is briefly unavailable.
        ConnectRetry = 3
    }));
builder.Services.AddSingleton<RedisCacheService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.MapGet("/", () => Results.Ok(new
{
    service = "Redis Caching Demo API",
    docs = "/swagger",
    try = new[] { "GET /api/products", "GET /api/products/1", "GET /api/products/benchmark", "GET /api/cache/stats" }
}));

app.Run();
