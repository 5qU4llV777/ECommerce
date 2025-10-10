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

// ✅ ✅ ✅ DOCUMENTAÇÃO INTERATIVA COMPLETA (CORRIGIDA - UTF-8)
app.MapGet("/docs", () =>
{
    var html = @"
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset='UTF-8'>
        <title>📚 E-commerce - Documentação Completa</title>
        <style>
            body { font-family: Arial, sans-serif; margin: 40px; }
            .service { margin: 30px 0; padding: 20px; border: 1px solid #ddd; border-radius: 8px; }
            .endpoint { background: #f8f9fa; padding: 15px; margin: 10px 0; border-radius: 6px; border-left: 4px solid #007bff; }
            .method { display: inline-block; padding: 6px 12px; border-radius: 4px; color: white; font-weight: bold; margin-right: 15px; width: 80px; text-align: center; }
            .get { background: #28a745; }
            .post { background: #007bff; }
            .put { background: #ffc107; color: black; }
            .delete { background: #dc3545; }
            .test-btn { background: #6c757d; color: white; padding: 8px 16px; border: none; border-radius: 4px; cursor: pointer; margin-left: 15px; font-size: 14px; }
            .test-btn:hover { background: #5a6268; }
            .auth-badge { background: #17a2b8; color: white; padding: 2px 8px; border-radius: 12px; font-size: 12px; margin-left: 10px; }
            .description { color: #666; margin: 5px 0; font-style: italic; }
            .json-example { background: #2d3748; color: #e2e8f0; padding: 10px; border-radius: 4px; font-family: monospace; margin: 5px 0; font-size: 12px; }
        </style>
        <script>
            function testEndpoint(method, path) {
                const url = 'http://localhost:5002' + path;
                if (method === 'GET') {
                    window.open(url, '_blank');
                } else {
                    const newWindow = window.open('', '_blank');
                    newWindow.document.write(`
                        <html>
                            <head>
                                <meta charset='UTF-8'>
                                <title>Teste: ${method} ${path}</title>
                            </head>
                            <body style='font-family: Arial; margin: 20px;'>
                                <h2>🔧 Teste: ${method} ${path}</h2>
                                <p><strong>URL:</strong> ${url}</p>
                                <p><strong>Método:</strong> ${method}</p>
                                <p>💡 Use o Postman, Insomnia ou curl para testar este endpoint.</p>
                                <p>📝 Exemplo de comando curl:</p>
                                <pre style='background: #f4f4f4; padding: 10px; border-radius: 4px;'>
curl -X ${method} '${url}' \\
  -H 'Content-Type: application/json' \\
  -d '{}'</pre>
                                <button onclick='window.close()'>Fechar</button>
                            </body>
                        </html>
                    `);
                }
            }
            
            function copyJson(jsonText) {
                navigator.clipboard.writeText(jsonText).then(() => {
                    alert('JSON copiado para a área de transferência!');
                });
            }
        </script>
    </head>
    <body>
        <h1>🎯 E-commerce - Documentação Completa</h1>
        <p><strong>Gateway URL:</strong> http://localhost:5002</p>
        <p><strong>Status:</strong> <span style='color: green;'>✅ Online</span></p>
        
        <div class='service'>
            <h2>📦 Catalog Service</h2>
            
            <div class='endpoint'>
                <span class='method post'>POST</span>
                <strong>/api/auth/login</strong>
                <button class='test-btn' onclick='testEndpoint(""POST"", ""/api/auth/login"")'>Testar</button>
                <div class='description'>Autenticar usuário e obter token JWT</div>
                <div class='json-example'>
                    {<br>
                    &nbsp;&nbsp;""email"": ""admin@catalog.com"",<br>
                    &nbsp;&nbsp;""password"": ""Admin123!""<br>
                    }
                    <button onclick='copyJson(this.parentNode.textContent)' style='margin-left: 10px; padding: 2px 8px; background: #718096; color: white; border: none; border-radius: 3px; cursor: pointer;'>Copiar</button>
                </div>
            </div>
            
            <div class='endpoint'>
                <span class='method post'>POST</span>
                <strong>/api/auth/register</strong>
                <button class='test-btn' onclick='testEndpoint(""POST"", ""/api/auth/register"")'>Testar</button>
                <div class='description'>Registrar novo usuário</div>
            </div>
            
            <div class='endpoint'>
                <span class='method get'>GET</span>
                <strong>/api/catalog/products</strong>
                <button class='test-btn' onclick='testEndpoint(""GET"", ""/api/catalog/products"")'>Testar</button>
                <div class='description'>Listar todos os produtos (Público)</div>
            </div>
            
            <div class='endpoint'>
                <span class='method post'>POST</span>
                <strong>/api/catalog</strong>
                <span class='auth-badge'>Auth</span>
                <button class='test-btn' onclick='testEndpoint(""POST"", ""/api/catalog"")'>Testar</button>
                <div class='description'>Criar novo produto (Requer autenticação)</div>
                <div class='json-example'>
                    {<br>
                    &nbsp;&nbsp;""name"": ""MacBook Pro M3"",<br>
                    &nbsp;&nbsp;""description"": ""Laptop Apple"",<br>
                    &nbsp;&nbsp;""price"": 12999.99,<br>
                    &nbsp;&nbsp;""stock"": 50<br>
                    }
                    <button onclick='copyJson(this.parentNode.textContent)' style='margin-left: 10px; padding: 2px 8px; background: #718096; color: white; border: none; border-radius: 3px; cursor: pointer;'>Copiar</button>
                </div>
            </div>
            
            <div class='endpoint'>
                <span class='method get'>GET</span>
                <strong>/api/catalog/{id}</strong>
                <button class='test-btn' onclick='testEndpoint(""GET"", ""/api/catalog/1"")'>Testar</button>
                <div class='description'>Buscar produto por ID</div>
            </div>
        </div>
        
        <div class='service'>
            <h2>💰 Sales Service</h2>
            
            <div class='endpoint'>
                <span class='method post'>POST</span>
                <strong>/api/sales/orders</strong>
                <span class='auth-badge'>Auth</span>
                <button class='test-btn' onclick='testEndpoint(""POST"", ""/api/sales/orders"")'>Testar</button>
                <div class='description'>Criar novo pedido (Requer autenticação)</div>
                <div class='json-example'>
                    {<br>
                    &nbsp;&nbsp;""customerName"": ""João Silva"",<br>
                    &nbsp;&nbsp;""items"": [<br>
                    &nbsp;&nbsp;&nbsp;&nbsp;{<br>
                    &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;""productId"": ""1"",<br>
                    &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;""quantity"": 2,<br>
                    &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;""unitPrice"": 12999.99<br>
                    &nbsp;&nbsp;&nbsp;&nbsp;}<br>
                    &nbsp;&nbsp;]<br>
                    }
                    <button onclick='copyJson(this.parentNode.textContent)' style='margin-left: 10px; padding: 2px 8px; background: #718096; color: white; border: none; border-radius: 3px; cursor: pointer;'>Copiar</button>
                </div>
            </div>
            
            <div class='endpoint'>
                <span class='method get'>GET</span>
                <strong>/api/sales/orders/{id}</strong>
                <span class='auth-badge'>Auth</span>
                <button class='test-btn' onclick='testEndpoint(""GET"", ""/api/sales/orders/1"")'>Testar</button>
                <div class='description'>Buscar pedido por ID</div>
            </div>
            
            <div class='endpoint'>
                <span class='method get'>GET</span>
                <strong>/api/sales/orders</strong>
                <span class='auth-badge'>Auth</span>
                <button class='test-btn' onclick='testEndpoint(""GET"", ""/api/sales/orders"")'>Testar</button>
                <div class='description'>Listar todos os pedidos (Admin)</div>
            </div>
        </div>
        
        <div class='service'>
            <h2>🔍 Testes & Monitoramento</h2>
            
            <div class='endpoint'>
                <span class='method get'>GET</span>
                <strong>/health</strong>
                <button class='test-btn' onclick='testEndpoint(""GET"", ""/health"")'>Testar</button>
                <div class='description'>Health check do Gateway</div>
            </div>
            
            <div class='endpoint'>
                <span class='method get'>GET</span>
                <strong>/catalog/health</strong>
                <button class='test-btn' onclick='testEndpoint(""GET"", ""/catalog/health"")'>Testar</button>
                <div class='description'>Health check do CatalogService via Gateway</div>
            </div>
            
            <div class='endpoint'>
                <span class='method get'>GET</span>
                <strong>/sales/health</strong>
                <button class='test-btn' onclick='testEndpoint(""GET"", ""/sales/health"")'>Testar</button>
                <div class='description'>Health check do SalesService via Gateway</div>
            </div>
            
            <div class='endpoint'>
                <span class='method get'>GET</span>
                <strong>/test-all</strong>
                <button class='test-btn' onclick='testEndpoint(""GET"", ""/test-all"")'>Testar</button>
                <div class='description'>Testar todos os serviços</div>
            </div>
        </div>
        
        <div class='service'>
            <h2>🔗 Links Úteis</h2>
            <ul>
                <li><a href='/swagger' target='_blank'>🎯 Swagger do Gateway</a></li>
                <li><a href='/swagger-links' target='_blank'>📚 Links dos Swaggers</a></li>
                <li><a href='http://localhost:5000/swagger' target='_blank'>📦 Swagger do CatalogService</a></li>
                <li><a href='http://localhost:5001/swagger' target='_blank'>💰 Swagger do SalesService</a></li>
                <li><a href='http://localhost:15672' target='_blank'>🐰 RabbitMQ Management</a></li>
            </ul>
        </div>
        
        <div class='service'>
            <h2>🔐 Autenticação JWT</h2>
            <p>Para endpoints marcados com <span class='auth-badge'>Auth</span>, adicione no header:</p>
            <div class='json-example'>
                Authorization: Bearer seu_token_jwt
            </div>
            <p>Obtenha o token fazendo login em <strong>POST /api/auth/login</strong></p>
        </div>
    </body>
    </html>";

    return Results.Text(html, "text/html; charset=utf-8");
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
            .card { background: white; padding: 20px; margin: 15px 0; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }
        </style>
    </head>
    <body>
        <h1>🚀 E-commerce API Gateway</h1>
        <p><span class='status healthy'>Healthy</span> Running on port 5002</p>
        
        <div class='card'>
            <h2>📋 Quick Access:</h2>
            <ul>
                <li><a href='/docs'>📚 Documentação Completa</a></li>
                <li><a href='/swagger'>🎯 Swagger API</a></li>
                <li><a href='/health'>🔍 Gateway Health</a></li>
                <li><a href='/test-all'>🎯 Test All Services</a></li>
            </ul>
        </div>
        
        <div class='card'>
            <h2>🔗 Service Documentation:</h2>
            <ul>
                <li><strong>Catalog Service:</strong> 
                    <a href='http://localhost:5000/swagger' target='_blank'>Swagger:5000</a> | 
                    <a href='/api/catalog/products'>Via Gateway</a>
                </li>
                <li><strong>Sales Service:</strong> 
                    <a href='http://localhost:5001/swagger' target='_blank'>Swagger:5001</a> | 
                    <a href='/api/sales/orders'>Via Gateway</a>
                </li>
                <li><strong>API Gateway:</strong> 
                    <a href='/swagger' target='_blank'>Swagger Local</a>
                </li>
                <li><strong>RabbitMQ:</strong> 
                    <a href='http://localhost:15672' target='_blank'>Management:15672</a>
                </li>
            </ul>
        </div>
        
        <div class='card'>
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
        </div>
        
        <footer style='margin-top: 40px; padding-top: 20px; border-top: 1px solid #ddd;'>
            <p>🎉 Sistema de E-commerce com Microserviços - Gateway Unificado</p>
        </footer>
    </body>
    </html>";
    
    return Results.Text(html, "text/html");
});

Console.WriteLine("🚀 API Gateway started on http://localhost:5002");
Console.WriteLine("📚 Documentation:");
Console.WriteLine("   🌐 Gateway Dashboard: http://localhost:5002");
Console.WriteLine("   📚 Complete Docs:     http://localhost:5002/docs");
Console.WriteLine("   🎯 Swagger API:       http://localhost:5002/swagger");
Console.WriteLine("   🔗 Swagger Links:     http://localhost:5002/swagger-links");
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