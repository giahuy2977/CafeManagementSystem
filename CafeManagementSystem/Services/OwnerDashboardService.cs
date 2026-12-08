using System;
using System.Collections.Generic;
using CafeManagementSystem.Data;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Services
{
    /// <summary>
    /// Service xử lý nghiệp vụ Tổng quan & Báo cáo KPI dành cho Chủ quán.
    /// Thuộc trách nhiệm của Gia Huy (Bước 4: 07–09/12)
    /// </summary>
    public class OwnerDashboardService
    {
        private readonly OwnerDashboardDao _dashboardDao;

        public OwnerDashboardService()
            : this(new OwnerDashboardDao())
        {
        }

        public OwnerDashboardService(OwnerDashboardDao dashboardDao)
        {
            _dashboardDao = dashboardDao;
        }

        public OwnerDashboardSummary GetSummaryMetrics(DateTime fromDate, DateTime toDate)
        {
            EnsureOwnerAccess("xem báo cáo tổng quan kinh doanh");
            ValidateDateRange(fromDate, toDate);
            return _dashboardDao.GetSummaryMetrics(fromDate, toDate);
        }

        public OwnerDashboardSummary GetPreviousPeriodSummary(DateTime fromDate, DateTime toDate)
        {
            EnsureOwnerAccess("xem báo cáo so sánh kỳ trước");
            ValidateDateRange(fromDate, toDate);

            int totalDays = (toDate.Date - fromDate.Date).Days + 1;
            DateTime prevTo = fromDate.Date.AddDays(-1);
            DateTime prevFrom = prevTo.AddDays(-(totalDays - 1));

            return _dashboardDao.GetSummaryMetrics(prevFrom, prevTo);
        }

        public List<TopProductReportItem> GetTopSellingProducts(DateTime fromDate, DateTime toDate, int topN = 10)
        {
            EnsureOwnerAccess("xem bảng xếp hạng sản phẩm bán chạy");
            ValidateDateRange(fromDate, toDate);

            if (topN <= 0)
            {
                throw new ArgumentException("Số lượng sản phẩm Top phải lớn hơn 0.");
            }

            return _dashboardDao.GetTopSellingProducts(fromDate, toDate, topN);
        }

        public List<Attendance> GetActiveStaffToday()
        {
            EnsureOwnerAccess("xem danh sách nhân sự trực ca hôm nay");
            return _dashboardDao.GetActiveStaffToday();
        }

        private static void EnsureOwnerAccess(string actionDescription)
        {
            if (!UserSession.IsOwner)
            {
                throw new UnauthorizedAccessException($"Chỉ Chủ quán mới có quyền {actionDescription}.");
            }
        }

        private static void ValidateDateRange(DateTime fromDate, DateTime toDate)
        {
            if (fromDate.Date > toDate.Date)
            {
                throw new ArgumentException("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            }
        }
    }
}
