using System.Threading.Tasks;

namespace SalesService.Services
{
    public interface IStockService
    {
        Task<bool> CheckStockAsync(string productId, int quantity);
        Task<bool> UpdateStockAsync(string productId, int quantityChange);
    }
}