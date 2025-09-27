using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using CatalogService.Data;
using CatalogService.Services;
using CatalogService.Messaging;
using CatalogService.Models;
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
        Title = "CatalogService", 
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
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=catalog.db"));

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

// Register Services
builder.Services.AddScoped<IAuthService, AuthService>();

// RabbitMQ Configuration
var rabbitMQHost = builder.Configuration["RabbitMQ:HostName"] ?? "localhost";
var rabbitMQUser = builder.Configuration["RabbitMQ:UserName"] ?? "guest";
var rabbitMQPass = builder.Configuration["RabbitMQ:Password"] ?? "guest";

// ✅ CORREÇÃO: Adicione o logger ao EventPublisher
builder.Services.AddSingleton<IEventPublisher>(provider =>
{
    var logger = provider.GetRequiredService<ILogger<EventPublisher>>();
    return new EventPublisher(rabbitMQHost, rabbitMQUser, rabbitMQPass, logger);
});

// ✅ COMENTADO TEMPORARIAMENTE - Desabilita o BackgroundService problemático
builder.Services.AddHostedService<OrderBackgroundService>();
builder.Services.AddSingleton<IConfiguration>(builder.Configuration);
builder.Services.AddHostedService<ProductEventConsumer>();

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

// ✅ HEALTH CHECK ÚNICO (sem duplicação)
app.MapGet("/health", () => 
{
    Console.WriteLine("✅ Health check executado com sucesso");
    return Results.Ok(new { 
        status = "Healthy", 
        timestamp = DateTime.UtcNow,
        service = "CatalogService",
        environment = app.Environment.EnvironmentName
    });
});

// ✅ SIMPLE TEST ENDPOINT
app.MapGet("/test", () => 
{
    return Results.Ok(new { message = "Hello from Catalog Service!" });
});

// ✅ RABBITMQ TEST ENDPOINT - CORRIGIDO
app.MapGet("/test-rabbit", async (IEventPublisher eventPublisher) =>
{
    try
    {
        var testOrder = new Order
        {
            Id = new Random().Next(1000, 9999),
            CustomerName = "Test User",
            TotalPrice = 100.00m,
            Status = OrderStatus.Pending,
            Items = new List<OrderItem>
            {
                new OrderItem
                {
                    ProductId = "1",
                    Quantity = 1,
                    UnitPrice = 100.00m
                }
            }
        };

        var orderEvent = new OrderEvent
        {
            EventType = "created",
            OrderData = new OrderData
            {
                OrderId = testOrder.Id,
                CustomerName = testOrder.CustomerName,
                TotalPrice = testOrder.TotalPrice,
                Status = testOrder.Status.ToString(),
                Items = testOrder.Items.Select(i => new OrderItemData
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                }).ToList()
            }
        };

        var success = eventPublisher.PublishOrderEvent(orderEvent);
        
        return Results.Ok(new { 
            success = success,
            message = "Mensagem de teste enviada para RabbitMQ",
            orderId = testOrder.Id,
            timestamp = DateTime.UtcNow
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erro no teste RabbitMQ: {ex.Message}");
    }
}).RequireAuthorization();

// ✅ CORREÇÃO: Initialize Database and Create Admin User (ASINCRONO)
try
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    // ✅ AGORA COM AWAIT - Database async
    await context.Database.EnsureCreatedAsync();
    
    // Criar usuário admin padrão se não existir
    if (!context.Users.Any())
    {
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        
        var registerRequest = new CatalogService.Models.RegisterRequest
        {
            Email = "admin@catalog.com",
            Password = "Admin123!",
            Role = "Admin"
        };
        
        await authService.RegisterAsync(registerRequest);
        Console.WriteLine("👤 Usuário admin criado: admin@catalog.com / Admin123!");
    }
    
    Console.WriteLine("✅ Database inicializado com sucesso");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Erro ao inicializar database: {ex.Message}");
}

Console.WriteLine("🔐 JWT Authentication configured!");
Console.WriteLine("🚀 CatalogService started on http://localhost:5000");
Console.WriteLine("📦 Endpoints disponíveis:");
Console.WriteLine("   GET    /health");
Console.WriteLine("   GET    /test");
Console.WriteLine("   GET    /test-rabbit (Auth)");
Console.WriteLine("   POST   /api/Auth/login");
Console.WriteLine("   POST   /api/Auth/register");
Console.WriteLine("   GET    /api/Catalog");
Console.WriteLine("   GET    /api/Catalog/products");
Console.WriteLine("   POST   /api/Catalog");

app.Run();