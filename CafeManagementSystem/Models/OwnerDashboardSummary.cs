namespace CafeManagementSystem.Models
{
    /// <summary>
    /// DTO tổng hợp các chỉ số KPI kinh doanh cho màn hình Dashboard Chủ quán.
    /// Thuộc trách nhiệm của Gia Huy (Bước 2 & 3)
    /// </summary>
    public class OwnerDashboardSummary
    {
        public decimal TotalRevenue { get; set; }
        public decimal EstimatedProfit { get; set; }
        public int CompletedOrderCount { get; set; }
        public decimal AverageOrderValue { get; set; }
        public int OccupiedTablesCount { get; set; }
        public int TotalTablesCount { get; set; }

        public decimal OccupancyPercentage =>
            TotalTablesCount > 0 ? Math.Round((decimal)OccupiedTablesCount * 100m / TotalTablesCount, 1) : 0m;
    }
}
