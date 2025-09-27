using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CatalogService.Models;
using CatalogService.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CatalogController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<CatalogController> _logger;

        public CatalogController(AppDbContext context, ILogger<CatalogController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ✅ ROTA BASE: /api/Catalog
        [HttpGet]
        public IActionResult GetServiceInfo()
        {
            return Ok(new { 
                message = "Catalog Service is running",
                timestamp = DateTime.UtcNow,
                endpoints = new[] {
                    "GET    /api/Catalog           - Service info",
                    "GET    /api/Catalog/products  - List all products",
                    "POST   /api/Catalog           - Create new product",
                    "GET    /api/Catalog/{id}      - Get product by ID",
                    "GET    /api/Catalog/stock/{id} - Get product stock",
                    "PUT    /api/Catalog/{id}      - Update product",
                    "DELETE /api/Catalog/{id}      - Delete product",
                    "POST   /api/Catalog/stock/check - Check stock availability", // ✅ NOVO
                    "POST   /api/Catalog/stock/update - Update stock" // ✅ NOVO
                }
            });
        }

        // ✅ LISTAR TODOS PRODUTOS: /api/Catalog/products
        [HttpGet("products")]
        public async Task<ActionResult<IEnumerable<Product>>> GetProducts()
        {
            try
            {
                var products = await _context.Products.ToListAsync();
                _logger.LogInformation($"Retornando {products.Count} produtos");
                return Ok(products);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao listar produtos");
                return StatusCode(500, "Erro interno ao listar produtos");
            }
        }

        // ✅ OBTER PRODUTO POR ID: /api/Catalog/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Product>> GetProduct(int id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);

                if (product == null)
                {
                    _logger.LogWarning($"Produto {id} não encontrado");
                    return NotFound(new { message = $"Produto {id} não encontrado" });
                }

                return Ok(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erro ao obter produto {id}");
                return StatusCode(500, "Erro interno ao obter produto");
            }
        }

        // ✅ CRIAR NOVO PRODUTO: /api/Catalog
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Product>> CreateProduct([FromBody] Product product)
        {
            try
            {
                if (product == null)
                {
                    return BadRequest(new { message = "Dados do produto inválidos" });
                }

                _logger.LogInformation($"Criando produto: {product.Name}");
                _context.Products.Add(product);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Produto criado com ID: {product.Id}");
                return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao criar produto");
                return StatusCode(500, new { message = "Erro interno ao criar produto" });
            }
        }

        // ✅ ATUALIZAR PRODUTO: /api/Catalog/{id}
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateProduct(int id, [FromBody] Product product)
        {
            try
            {
                if (id != product.Id)
                {
                    return BadRequest(new { message = "ID do produto não corresponde" });
                }

                _context.Entry(product).State = EntityState.Modified;
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Produto {id} atualizado");
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erro ao atualizar produto {id}");
                return StatusCode(500, new { message = "Erro interno ao atualizar produto" });
            }
        }

        // ✅ DELETAR PRODUTO: /api/Catalog/{id}
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);
                if (product == null)
                {
                    return NotFound(new { message = $"Produto {id} não encontrado" });
                }

                _context.Products.Remove(product);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Produto {id} removido");
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erro ao remover produto {id}");
                return StatusCode(500, new { message = "Erro interno ao remover produto" });
            }
        }

        // ✅ CONSULTAR ESTOQUE: /api/Catalog/stock/{id}
        [HttpGet("stock/{id}")]
        [Authorize(Roles = "User,Admin")]
        public async Task<ActionResult> GetStockInfo(int id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);

                if (product == null)
                {
                    _logger.LogWarning($"Produto {id} não encontrado para consulta de estoque");
                    return NotFound(new { message = $"Produto {id} não encontrado" });
                }

                _logger.LogInformation($"Consulta estoque - Produto: {product.Name}, Estoque: {product.Stock}");

                return Ok(new
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    CurrentStock = product.Stock,
                    Status = product.Stock > 0 ? "Em estoque" : "Fora de estoque",
                    LastUpdated = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erro ao consultar estoque do produto {id}");
                return StatusCode(500, new { message = "Erro interno ao consultar estoque" });
            }
        }

        // ✅ ✅ ✅ ADICIONAR ESTES ENDPOINTS QUE ESTAVAM FALTANDO:

        // ✅ VERIFICAR DISPONIBILIDADE DE ESTOQUE: /api/Catalog/stock/check
        [HttpPost("stock/check")]
        public async Task<ActionResult<StockCheckResponse>> CheckStock([FromBody] StockCheckRequest request)
        {
            try
            {
                _logger.LogInformation($"Verificando estoque: Produto {request.ProductId}, Quantidade {request.Quantity}");

                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.Id.ToString() == request.ProductId);

                if (product == null)
                {
                    _logger.LogWarning($"Produto {request.ProductId} não encontrado");
                    return NotFound(new { message = "Product not found" });
                }

                var isAvailable = product.Stock >= request.Quantity;
                
                _logger.LogInformation($"Resultado verificação: {(isAvailable ? "DISPONÍVEL" : "INSUFICIENTE")} - Estoque: {product.Stock}, Solicitado: {request.Quantity}");

                return Ok(new StockCheckResponse
                {
                    IsAvailable = isAvailable,
                    CurrentStock = product.Stock,
                    RequestedQuantity = request.Quantity,
                    Message = isAvailable ? "Stock available" : "Insufficient stock"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking stock");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // ✅ ATUALIZAR ESTOQUE: /api/Catalog/stock/update
        [HttpPost("stock/update")]
        public async Task<ActionResult> UpdateStock([FromBody] StockUpdateRequest request)
        {
            try
            {
                _logger.LogInformation($"Atualizando estoque: Produto {request.ProductId}, Quantidade {request.Quantity}, Operação: {request.Operation}");

                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.Id.ToString() == request.ProductId);

                if (product == null)
                {
                    _logger.LogWarning($"Produto {request.ProductId} não encontrado para atualização");
                    return NotFound(new { message = "Product not found" });
                }

                // ✅ ATUALIZAR ESTOQUE (venda = negativo, reposição = positivo)
                if (request.Operation == "sale")
                {
                    product.Stock -= request.Quantity;
                    _logger.LogInformation($"Venda: Estoque do produto {product.Name} reduzido em {request.Quantity}. Novo estoque: {product.Stock}");
                }
                else // restock
                {
                    product.Stock += request.Quantity;
                    _logger.LogInformation($"Reposição: Estoque do produto {product.Name} aumentado em {request.Quantity}. Novo estoque: {product.Stock}");
                }

                await _context.SaveChangesAsync();

                return Ok(new 
                { 
                    message = "Stock updated successfully",
                    productId = request.ProductId,
                    productName = product.Name,
                    newStock = product.Stock,
                    operation = request.Operation
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating stock");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }
    }
}