using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Data
{
    /// <summary>
    /// DAO tổng hợp số liệu KPI, Top sản phẩm và Nhân sự trực ca cho Chủ quán.
    /// Thuộc trách nhiệm của Gia Huy (Bước 2 & 3)
    /// </summary>
    public class OwnerDashboardDao
    {
        public OwnerDashboardSummary GetSummaryMetrics(DateTime fromDate, DateTime toDate)
        {
            const string salesSql = @"
                SELECT
                    ISNULL(SUM(o.TotalAmount), 0) AS TotalRevenue,
                    COUNT(o.OrderId) AS CompletedOrderCount,
                    CASE WHEN COUNT(o.OrderId) > 0
                         THEN ISNULL(SUM(o.TotalAmount), 0) / COUNT(o.OrderId)
                         ELSE 0 END AS AverageOrderValue,
                    ISNULL(SUM(o.TotalAmount), 0) - ISNULL((
                        SELECT SUM(od.Quantity * od.UnitCost)
                        FROM OrderDetail od
                        INNER JOIN Orders o2 ON od.OrderId = o2.OrderId
                        WHERE o2.Status = N'Completed'
                          AND o2.PaidAt >= @FromDate
                          AND o2.PaidAt < @ToDateNextDay
                    ), 0) AS EstimatedProfit
                FROM Orders o
                WHERE o.Status = N'Completed'
                  AND o.PaidAt >= @FromDate
                  AND o.PaidAt < @ToDateNextDay;";

            const string tableSql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN Status = N'Occupied' THEN 1 ELSE 0 END), 0) AS OccupiedTablesCount,
                    COUNT(*) AS TotalTablesCount
                FROM CoffeeTable
                WHERE IsActive = 1;";

            var summary = new OwnerDashboardSummary();
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();

            using (var salesCmd = new SqlCommand(salesSql, conn))
            {
                salesCmd.Parameters.AddWithValue("@FromDate", fromDate.Date);
                salesCmd.Parameters.AddWithValue("@ToDateNextDay", toDate.Date.AddDays(1));

                using var reader = salesCmd.ExecuteReader();
                if (reader.Read())
                {
                    summary.TotalRevenue = reader.GetDecimal(reader.GetOrdinal("TotalRevenue"));
                    summary.CompletedOrderCount = reader.GetInt32(reader.GetOrdinal("CompletedOrderCount"));
                    summary.AverageOrderValue = reader.GetDecimal(reader.GetOrdinal("AverageOrderValue"));
                    summary.EstimatedProfit = reader.GetDecimal(reader.GetOrdinal("EstimatedProfit"));
                }
            }

            using (var tableCmd = new SqlCommand(tableSql, conn))
            using (var reader = tableCmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    summary.OccupiedTablesCount = reader.GetInt32(reader.GetOrdinal("OccupiedTablesCount"));
                    summary.TotalTablesCount = reader.GetInt32(reader.GetOrdinal("TotalTablesCount"));
                }
            }

            return summary;
        }

        public List<TopProductReportItem> GetTopSellingProducts(DateTime fromDate, DateTime toDate, int topN = 10)
        {
            const string sql = @"
                SELECT TOP (@TopN)
                    p.ProductId,
                    p.ProductName,
                    ISNULL(SUM(od.Quantity), 0) AS TotalQuantitySold,
                    ISNULL(SUM(od.LineTotal), 0) AS TotalRevenue,
                    ISNULL(SUM(od.Quantity * od.UnitCost), 0) AS TotalCost,
                    ISNULL(SUM(od.LineTotal), 0) - ISNULL(SUM(od.Quantity * od.UnitCost), 0) AS Profit
                FROM OrderDetail od
                INNER JOIN Orders o ON od.OrderId = o.OrderId
                INNER JOIN Product p ON od.ProductId = p.ProductId
                WHERE o.Status = N'Completed'
                  AND o.PaidAt >= @FromDate
                  AND o.PaidAt < @ToDateNextDay
                GROUP BY p.ProductId, p.ProductName
                ORDER BY TotalQuantitySold DESC, TotalRevenue DESC;";

            var list = new List<TopProductReportItem>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TopN", topN);
            cmd.Parameters.AddWithValue("@FromDate", fromDate.Date);
            cmd.Parameters.AddWithValue("@ToDateNextDay", toDate.Date.AddDays(1));

            conn.Open();
            using var reader = cmd.ExecuteReader();
            int rank = 1;
            while (reader.Read())
            {
                list.Add(new TopProductReportItem
                {
                    Rank = rank++,
                    ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
                    ProductName = reader.GetString(reader.GetOrdinal("ProductName")),
                    TotalQuantitySold = reader.GetInt32(reader.GetOrdinal("TotalQuantitySold")),
                    TotalRevenue = reader.GetDecimal(reader.GetOrdinal("TotalRevenue")),
                    TotalCost = reader.GetDecimal(reader.GetOrdinal("TotalCost")),
                    Profit = reader.GetDecimal(reader.GetOrdinal("Profit"))
                });
            }
            return list;
        }

        public List<Attendance> GetActiveStaffToday()
        {
            const string sql = @"
                SELECT
                    a.AttendanceId,
                    a.AccountId,
                    a.WorkShiftId,
                    a.CheckInTime,
                    a.CheckOutTime,
                    a.WorkHours,
                    a.Note,
                    acc.DisplayName AS StaffName,
                    acc.HourlyRate,
                    ISNULL(ws.ShiftName, N'Ngoài ca phân công') AS ShiftName
                FROM Attendance a
                INNER JOIN Account acc ON a.AccountId = acc.AccountId
                LEFT JOIN WorkShift ws ON a.WorkShiftId = ws.WorkShiftId
                WHERE a.CheckInTime >= CAST(GETDATE() AS DATE)
                  AND a.CheckInTime < DATEADD(DAY, 1, CAST(GETDATE() AS DATE))
                ORDER BY CASE WHEN a.CheckOutTime IS NULL THEN 0 ELSE 1 END, a.CheckInTime DESC;";

            var list = new List<Attendance>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(AttendanceDao.MapAttendance(reader));
            }
            return list;
        }
    }
}
