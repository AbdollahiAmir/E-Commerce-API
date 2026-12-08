namespace Shop_API.DTOs.ReportDTOs
{
    public class InventoryReportDto
    {
        public int InStock { get; set; }

        public int LowStock { get; set; }

        public int OutOfStock { get; set; }

        public decimal StockValueAtPrice { get; set; }

        public decimal StockValueAtCost { get; set; }

        public int ItemsWithoutCost { get; set; }

        public List<LowStockItemDto> LowStockItems { get; set; } = [];
    }

    public class LowStockItemDto
    {
        public int VariantId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = null!;

        public string Sku { get; set; } = null!;

        public int Stock { get; set; }
    }
}
