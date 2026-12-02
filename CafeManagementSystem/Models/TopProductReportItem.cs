namespace CafeManagementSystem.Models
{
    /// <summary>
    /// DTO biểu diễn một dòng trong bảng xếp hạng Top sản phẩm bán chạy của Chủ quán.
    /// Thuộc trách nhiệm của Gia Huy (Bước 2 & 3)
    /// </summary>
    public class TopProductReportItem
    {
        public int Rank { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int TotalQuantitySold { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalCost { get; set; }
        public decimal Profit { get; set; }
    }
}
