using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;
using SalesService.Models; // ✅ Adicione esta linha

namespace SalesService.Services
{
    public class StockService : IStockService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<StockService> _logger;

        public StockService(HttpClient httpClient, ILogger<StockService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<bool> CheckStockAsync(string productId, int quantity)
        {
            try
            {
                var request = new { ProductId = productId, Quantity = quantity };
                var response = await _httpClient.PostAsJsonAsync("api/catalog/stock/check", request);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<StockCheckResponse>();
                    return result?.IsAvailable ?? false;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao verificar estoque");
                return false;
            }
        }

        public async Task<bool> UpdateStockAsync(string productId, int quantityChange)
        {
            try
            {
                var request = new 
                { 
                    ProductId = productId, 
                    Quantity = quantityChange,
                    Operation = quantityChange < 0 ? "sale" : "restock"
                };
                
                var response = await _httpClient.PostAsJsonAsync("api/catalog/stock/update", request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao atualizar estoque");
                return false;
            }
        }
    }

}