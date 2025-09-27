using System.Collections.Generic;

namespace CatalogService.Messaging
{
    public class OrderEvent
    {
        public required string EventType { get; set; }
        public required OrderData OrderData { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public class OrderData
    {
        public int OrderId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public List<OrderItemData> Items { get; set; } = new List<OrderItemData>();
        public decimal TotalPrice { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class OrderItemData
    {
        public string ProductId { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}