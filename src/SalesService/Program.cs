using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using SalesService.Data;
using Polly;
using Polly.Extensions.Http;
using Microsoft.Extensions.Http;
using SalesService.Messaging;
using SalesService.Services;
using Microsoft.OpenApi.Models; // ✅ USING ADICIONADO

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// ✅ SWAGGER CONFIGURADO COM JWT
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "SalesService", 
        Version = "v1" 
    });
    
    // 🔐 CONFIGURAÇÃO JWT PARA SWAGGER
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Digite: Bearer {seu_token_jwt}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

// Database Context
builder.Services.AddDbContext<SalesDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("SalesDatabase") ?? "Data Source=sales.db"));

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("Jwt");
var key = Encoding.UTF8.GetBytes(jwtSettings["Key"] ?? "SuaChaveSecretaAqui32Caracteres");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "ECommerceApi",
            ValidAudience = "ECommerceUsers", 
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };
    });

builder.Services.AddAuthorization();

// RabbitMQ Configuration
var rabbitMQHost = builder.Configuration["RabbitMQ:HostName"] ?? "localhost";
var rabbitMQUser = builder.Configuration["RabbitMQ:UserName"] ?? "guest";
var rabbitMQPass = builder.Configuration["RabbitMQ:Password"] ?? "guest";

builder.Services.AddSingleton<IEventPublisher>(provider =>
{
    var logger = provider.GetRequiredService<ILogger<EventPublisher>>();
    return new EventPublisher(rabbitMQHost, rabbitMQUser, rabbitMQPass, logger);
});

// Register Services
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IStockService, StockService>();

// ✅ HTTP CLIENT PARA STOCK SERVICE
builder.Services.AddHttpClient<IStockService, StockService>(client =>
{
    client.BaseAddress = new Uri("http://catalogservice:8080/");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
})
.AddPolicyHandler(GetRetryPolicy())
.AddPolicyHandler(GetCircuitBreakerPolicy());

// Add Logging
builder.Services.AddLogging();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "SalesService" }));

// Initialize Database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<SalesDbContext>();
    context.Database.EnsureCreated();
}

Console.WriteLine("🚀 SalesService started on http://localhost:5001");
Console.WriteLine("📦 Endpoints:");
Console.WriteLine("   POST   /api/orders");
Console.WriteLine("   GET    /api/orders/{id}");
Console.WriteLine("   GET    /api/orders (Admin only)");
Console.WriteLine("   PATCH  /api/orders/{id}/status (Admin only)");
Console.WriteLine("🔗 Stock Service Integration: ✅ Active");
Console.WriteLine("🐰 RabbitMQ Event Publisher: ✅ Active");

app.Run();

// ✅ POLICY HANDLERS PARA RESILIÊNCIA
static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.NotFound)
        .WaitAndRetryAsync(3, retryAttempt => 
            TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
            onRetry: (outcome, timespan, retryAttempt, context) =>
            {
                Console.WriteLine($"🔁 Retry attempt {retryAttempt} to catalog service");
            });
}

static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .CircuitBreakerAsync(
            handledEventsAllowedBeforeBreaking: 3,
            durationOfBreak: TimeSpan.FromSeconds(30),
            onBreak: (result, breakDelay, context) =>
            {
                Console.WriteLine($"⚡ Circuit breaker opened! Breaking for {breakDelay.TotalSeconds}s");
            },
            onReset: (context) =>
            {
                Console.WriteLine("🔌 Circuit breaker reset");
            },
            onHalfOpen: () =>
            {
                Console.WriteLine("⚠️ Circuit breaker half-open");
            });
}