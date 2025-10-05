using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Yarp.ReverseProxy.Forwarder;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// ✅ SWAGGER CONFIGURADO
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "E-Commerce API Gateway", 
        Version = "v1",
        Description = "Gateway unificado para CatalogService e SalesService"
    });
    
    // 🔐 CONFIGURAÇÃO JWT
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

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("Jwt");
var key = Encoding.UTF8.GetBytes(jwtSettings["Key"] ?? "YourSuperSecretKeyHereAtLeast32CharactersLong");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"] ?? "ECommerceApi",
            ValidAudience = jwtSettings["Audience"] ?? "ECommerceUsers",
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };
    });

builder.Services.AddAuthorization();

// Configurar YARP Reverse Proxy
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// ✅ ADICIONAR HTTP CLIENT PARA TESTES
builder.Services.AddHttpClient();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "E-Commerce API Gateway v1");
        c.RoutePrefix = "swagger"; // Acesse em /swagger
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapReverseProxy();

// ✅ HEALTH CHECK DO GATEWAY
app.MapGet("/health", () => 
{
    return Results.Ok(new { 
        status = "Healthy", 
        timestamp = DateTime.UtcNow,
        service = "ApiGateway"
    });
});

// ✅ ENDPOINTS DE TESTE DOS SERVIÇOS VIA GATEWAY (CORRIGIDOS)
app.MapGet("/catalog/health", async (IHttpClientFactory clientFactory) =>
{
    try
    {
        var client = clientFactory.CreateClient();
        // ✅ CORREÇÃO: Usar IP correto e porta 8080 (interna do container)
        var response = await client.GetAsync("http://172.18.0.3:8080/health");
        
        if (response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            return Results.Ok(new { 
                service = "CatalogService", 
                status = "Healthy via Gateway",
                directResponse = content
            });
        }
        
        return Results.Problem($"CatalogService unavailable: {response.StatusCode}");
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error contacting CatalogService: {ex.Message}");
    }
});

app.MapGet("/sales/health", async (IHttpClientFactory clientFactory) =>
{
    try
    {
        var client = clientFactory.CreateClient();
        // ✅ CORREÇÃO: Usar IP correto e porta 8080 (interna do container)
        var response = await client.GetAsync("http://172.18.0.4:8080/health");
        
        if (response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            return Results.Ok(new { 
                service = "SalesService", 
                status = "Healthy via Gateway",
                directResponse = content
            });
        }
        
        return Results.Problem($"SalesService unavailable: {response.StatusCode}");
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error contacting SalesService: {ex.Message}");
    }
});

// ✅ ENDPOINT PARA TESTAR TODOS OS SERVIÇOS (CORRIGIDO)
app.MapGet("/test-all", async (IHttpClientFactory clientFactory) =>
{
    var results = new List<object>();
    
    try
    {
        var client = clientFactory.CreateClient();
        
        // Test CatalogService
        var catalogResponse = await client.GetAsync("http://172.18.0.3:8080/health");
        results.Add(new {
            service = "CatalogService",
            status = catalogResponse.StatusCode.ToString(),
            healthy = catalogResponse.IsSuccessStatusCode
        });
        
        // Test SalesService
        var salesResponse = await client.GetAsync("http://172.18.0.4:8080/health");
        results.Add(new {
            service = "SalesService", 
            status = salesResponse.StatusCode.ToString(),
            healthy = salesResponse.IsSuccessStatusCode
        });
        
        return Results.Ok(new {
            timestamp = DateTime.UtcNow,
            gateway = "Healthy",
            services = results
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Gateway test error: {ex.Message}");
    }
});

// ✅ PÁGINA SWAGGER LINKS
app.MapGet("/swagger-links", () => 
{
    var html = @"
    <!DOCTYPE html>
    <html>
    <head>
        <title>🎯 E-commerce - Swagger Links</title>
        <style>
            body { font-family: Arial, sans-serif; margin: 40px; }
            .service { margin: 20px 0; padding: 15px; border-left: 4px solid #007bff; background: #f8f9fa; }
            a { text-decoration: none; color: #007bff; font-weight: bold; }
            a:hover { color: #0056b3; }
        </style>
    </head>
    <body>
        <h1>🚀 Swagger Documentation</h1>
        
        <div class='service'>
            <h2>📦 Catalog Service</h2>
            <p><a href='http://localhost:5000/swagger' target='_blank'>http://localhost:5000/swagger</a></p>
            <p><strong>Endpoints:</strong> Products, Authentication, Health</p>
        </div>
        
        <div class='service'>
            <h2>💰 Sales Service</h2>
            <p><a href='http://localhost:5001/swagger' target='_blank'>http://localhost:5001/swagger</a></p>
            <p><strong>Endpoints:</strong> Orders, Health</p>
        </div>
        
        <div class='service'>
            <h2>🌐 API Gateway</h2>
            <p><a href='/swagger' target='_blank'>/swagger</a> (Endpoints locais do Gateway)</p>
            <p><strong>Endpoints:</strong> Gateway health, routing, e testes</p>
        </div>
        
        <h3>🔗 URLs via Gateway:</h3>
        <ul>
            <li><strong>Catalog:</strong> http://localhost:5002/api/catalog/*</li>
            <li><strong>Auth:</strong> http://localhost:5002/api/auth/*</li>
            <li><strong>Sales:</strong> http://localhost:5002/api/sales/*</li>
        </ul>
    </body>
    </html>";
    
    return Results.Text(html, "text/html");
});

// ✅ PÁGINA INICIAL COM LINKS
app.MapGet("/", () =>
{
    var html = @"
    <!DOCTYPE html>
    <html>
    <head>
        <title>🚀 E-commerce API Gateway</title>
        <style>
            body { font-family: Arial, sans-serif; margin: 40px; }
            h1 { color: #333; }
            ul { list-style: none; padding: 0; }
            li { margin: 10px 0; }
            a { text-decoration: none; color: #007bff; font-weight: bold; }
            a:hover { color: #0056b3; }
            .status { padding: 5px 10px; border-radius: 4px; }
            .healthy { background: #d4edda; color: #155724; }
            .endpoint { background: #f8f9fa; padding: 10px; margin: 5px 0; border-radius: 4px; }
        </style>
    </head>
    <body>
        <h1>🚀 E-commerce API Gateway</h1>
        <p><span class='status healthy'>Healthy</span> Running on port 5002</p>
        
        <h2>📋 Quick Tests:</h2>
        <ul>
            <li><a href='/health'>🔍 Gateway Health</a></li>
            <li><a href='/catalog/health'>📦 Catalog Service Health</a></li>
            <li><a href='/sales/health'>💰 Sales Service Health</a></li>
            <li><a href='/test-all'>🎯 Test All Services</a></li>
            <li><a href='/swagger-links'>📚 Swagger Links</a></li>
        </ul>
        
        <h2>🔗 Service Documentation:</h2>
        <ul>
            <li><strong>Catalog Service:</strong> 
                <a href='http://localhost:5000/swagger' target='_blank'>Swagger:5000</a> | 
                <a href='http://localhost:5002/api/catalog/products'>Via Gateway</a>
            </li>
            <li><strong>Sales Service:</strong> 
                <a href='http://localhost:5001/swagger' target='_blank'>Swagger:5001</a> | 
                <a href='http://localhost:5002/api/sales/orders'>Via Gateway</a>
            </li>
            <li><strong>API Gateway:</strong> 
                <a href='/swagger' target='_blank'>Swagger Local</a>
            </li>
            <li><strong>RabbitMQ:</strong> 
                <a href='http://localhost:15672' target='_blank'>Management:15672</a>
            </li>
        </ul>
        
        <h2>🎯 Main Endpoints (via Gateway):</h2>
        <div class='endpoint'>
            <strong>GET</strong> <code>/api/catalog/products</code> - Listar produtos
        </div>
        <div class='endpoint'>
            <strong>POST</strong> <code>/api/auth/login</code> - Login
        </div>
        <div class='endpoint'>
            <strong>POST</strong> <code>/api/auth/register</code> - Registrar
        </div>
        <div class='endpoint'>
            <strong>POST</strong> <code>/api/catalog</code> - Criar produto (Auth)
        </div>
        <div class='endpoint'>
            <strong>POST</strong> <code>/api/sales/orders</code> - Criar pedido (Auth)
        </div>
        
        <h2>🔐 Authentication:</h2>
        <p>Use o token JWT nos headers: <code>Authorization: Bearer seu_token</code></p>
        
        <footer style='margin-top: 40px; padding-top: 20px; border-top: 1px solid #ddd;'>
            <p>🎉 Sistema de E-commerce com Microserviços</p>
        </footer>
    </body>
    </html>";
    
    return Results.Text(html, "text/html");
});

Console.WriteLine("🚀 API Gateway started on http://localhost:5002");
Console.WriteLine("📚 Documentation:");
Console.WriteLine("   🌐 Gateway Dashboard: http://localhost:5002");
Console.WriteLine("   📚 Swagger Links:     http://localhost:5002/swagger-links");
Console.WriteLine("   🔗 Catalog Swagger:   http://localhost:5000/swagger");
Console.WriteLine("   🔗 Sales Swagger:     http://localhost:5001/swagger");
Console.WriteLine("📦 Routes via Reverse Proxy:");
Console.WriteLine("   GET/POST /api/catalog/* → CatalogService");
Console.WriteLine("   GET/POST /api/sales/*   → SalesService");
Console.WriteLine("   POST     /api/auth/*    → CatalogService");
Console.WriteLine("🎯 Test Endpoints:");
Console.WriteLine("   GET /health             → Gateway Health");
Console.WriteLine("   GET /catalog/health     → Catalog Health");
Console.WriteLine("   GET /sales/health       → Sales Health");
Console.WriteLine("   GET /test-all           → Test All Services");

app.Run();