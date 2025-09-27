namespace CatalogService.Models
{
    public class StockCheckRequest
    {
        public string ProductId { get; set; } = string.Empty; // ✅ Valor padrão
        public int Quantity { get; set; }
    }
}