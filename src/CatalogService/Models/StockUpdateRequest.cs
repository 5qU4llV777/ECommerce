namespace CatalogService.Models
{
    public class StockUpdateRequest
    {
        public string ProductId { get; set; } = string.Empty; // ✅ Valor padrão
        public int Quantity { get; set; }
        public string Operation { get; set; } = string.Empty; // ✅ Valor padrão
    }
}