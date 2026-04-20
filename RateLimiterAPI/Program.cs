using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
using RateLimiterAPI.Services;
using RateLimiterAPI.Services.Metrics;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
// Add Swagger/OpenAPI services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add rate limiting configuration
builder.Services.Configure<RateLimitConfiguration>(builder.Configuration.GetSection("RateLimit"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<RateLimitConfiguration>>().Value);

// Add metrics services
builder.Services.AddSingleton<IRateLimitMetrics, RateLimitMetrics>();

// Add configuration validation
builder.Services.AddSingleton<IConfigurationValidator, ConfigurationValidator>();

// Validate configuration on startup
using var scope = builder.Services.BuildServiceProvider().CreateScope();
var config = scope.ServiceProvider.GetRequiredService<RateLimitConfiguration>();
var validator = scope.ServiceProvider.GetRequiredService<IConfigurationValidator>();
validator.ValidateConfiguration(config);

// Add rate limiting services following SOLID principles
builder.Services.AddSingleton<IRateLimitStorage, RateLimitStorage>();
builder.Services.AddSingleton<IClientIdentifierService, ClientIdentifierService>();
builder.Services.AddSingleton<IRateLimitService, RateLimitService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Development-specific configuration
}

// Enable Swagger UI
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Rate Limiter API v1");
    c.RoutePrefix = "";
    c.DocumentTitle = "Rate Limiter API Documentation";
});

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
