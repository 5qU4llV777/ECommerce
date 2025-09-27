using System.Collections.Generic;
using System.Threading.Tasks;
using SalesService.Models;

namespace SalesService.Services
{
    public interface IOrderService
    {
        Task<Order> CreateOrderAsync(CreateOrderRequest request);
        Task<Order?> GetOrderAsync(int id); // ✅ Adicione ? para nullable
        Task<List<Order>> GetOrdersAsync();
        Task<bool> UpdateOrderStatusAsync(int orderId, OrderStatus status);
    }
}