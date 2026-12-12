using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using Microsoft.Data.SqlClient;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;
using CafeManagementSystem.Services;

namespace CafeManagementSystem.ViewModels
{
    /// <summary>
    /// ViewModel điều khiển màn hình Tổng quan & Báo cáo Chủ quán (OwnerDashboardView).
    /// Thuộc trách nhiệm của Gia Huy (Bước 4: 07–09/12)
    /// </summary>
    public class OwnerDashboardViewModel : BaseViewModel, IDisposable
    {
        private readonly OwnerDashboardService _dashboardService;
        private bool _disposed;

        private DateTime _fromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        private DateTime _toDate = DateTime.Today;

        private string _totalRevenueText = "0đ";
        private string _revenueGrowthText = "Chưa có doanh thu trong kỳ";
        private bool _isRevenueGrowthPositive;
        private bool _isRevenueGrowthNegative;

        private string _estimatedProfitText = "0đ";
        private string _profitMarginText = "Doanh thu - Giá vốn món";

        private string _completedOrdersText = "0 đơn";
        private string _completedOrdersSubText = "Đơn đã thanh toán trong kỳ";

        private string _averageOrderValueText = "0đ";
        private string _averageOrderSubText = "Trung bình mỗi đơn hoàn thành";

        private int _occupiedTablesCount;
        private string _totalTablesText = " / 0 bàn";
        private string _occupancyText = "0.0% công suất quán";

        private string _activeStaffSummaryText = "0 đang trực";
        private string _statusMessage = string.Empty;
        private bool _isErrorMessage;

        public ObservableCollection<TopProductReportItem> TopSellingProducts { get; } = new();
        public ObservableCollection<Attendance> StaffOnDuty { get; } = new();

        public bool HasNoTopProducts => TopSellingProducts.Count == 0;
        public bool HasNoStaffOnDuty => StaffOnDuty.Count == 0;

        public DateTime FromDate
        {
            get => _fromDate;
            set => SetProperty(ref _fromDate, value);
        }

        public DateTime ToDate
        {
            get => _toDate;
            set => SetProperty(ref _toDate, value);
        }

        public string TotalRevenueText
        {
            get => _totalRevenueText;
            set => SetProperty(ref _totalRevenueText, value);
        }

        public string RevenueGrowthText
        {
            get => _revenueGrowthText;
            set => SetProperty(ref _revenueGrowthText, value);
        }

        public bool IsRevenueGrowthPositive
        {
            get => _isRevenueGrowthPositive;
            set => SetProperty(ref _isRevenueGrowthPositive, value);
        }

        public bool IsRevenueGrowthNegative
        {
            get => _isRevenueGrowthNegative;
            set => SetProperty(ref _isRevenueGrowthNegative, value);
        }

        public string EstimatedProfitText
        {
            get => _estimatedProfitText;
            set => SetProperty(ref _estimatedProfitText, value);
        }

        public string ProfitMarginText
        {
            get => _profitMarginText;
            set => SetProperty(ref _profitMarginText, value);
        }

        public string CompletedOrdersText
        {
            get => _completedOrdersText;
            set => SetProperty(ref _completedOrdersText, value);
        }

        public string CompletedOrdersSubText
        {
            get => _completedOrdersSubText;
            set => SetProperty(ref _completedOrdersSubText, value);
        }

        public string AverageOrderValueText
        {
            get => _averageOrderValueText;
            set => SetProperty(ref _averageOrderValueText, value);
        }

        public string AverageOrderSubText
        {
            get => _averageOrderSubText;
            set => SetProperty(ref _averageOrderSubText, value);
        }

        public int OccupiedTablesCount
        {
            get => _occupiedTablesCount;
            set => SetProperty(ref _occupiedTablesCount, value);
        }

        public string TotalTablesText
        {
            get => _totalTablesText;
            set => SetProperty(ref _totalTablesText, value);
        }

        public string OccupancyText
        {
            get => _occupancyText;
            set => SetProperty(ref _occupancyText, value);
        }

        public string ActiveStaffSummaryText
        {
            get => _activeStaffSummaryText;
            set => SetProperty(ref _activeStaffSummaryText, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                if (SetProperty(ref _statusMessage, value))
                {
                    OnPropertyChanged(nameof(HasStatusMessage));
                }
            }
        }

        public bool IsErrorMessage
        {
            get => _isErrorMessage;
            set => SetProperty(ref _isErrorMessage, value);
        }

        public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

        public ICommand FilterTodayCommand { get; }
        public ICommand FilterThisMonthCommand { get; }
        public ICommand FilterCommand { get; }
        public ICommand RefreshCommand { get; }

        public OwnerDashboardViewModel()
            : this(new OwnerDashboardService())
        {
        }

        public OwnerDashboardViewModel(OwnerDashboardService dashboardService)
        {
            _dashboardService = dashboardService;

            FilterTodayCommand = new RelayCommand(ExecuteFilterToday);
            FilterThisMonthCommand = new RelayCommand(ExecuteFilterThisMonth);
            FilterCommand = new RelayCommand(LoadData);
            RefreshCommand = new RelayCommand(LoadData);

            UserSession.SessionChanged += LoadData;
            LoadData();
        }

        private void ExecuteFilterToday()
        {
            FromDate = DateTime.Today;
            ToDate = DateTime.Today;
            LoadData();
        }

        private void ExecuteFilterThisMonth()
        {
            FromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            ToDate = DateTime.Today;
            LoadData();
        }

        public void LoadData()
        {
            ClearStatusMessage();
            var viCulture = CultureInfo.GetCultureInfo("vi-VN");

            try
            {
                OwnerDashboardSummary current = _dashboardService.GetSummaryMetrics(FromDate, ToDate);
                OwnerDashboardSummary previous = _dashboardService.GetPreviousPeriodSummary(FromDate, ToDate);
                var topProducts = _dashboardService.GetTopSellingProducts(FromDate, ToDate, topN: 10);
                var activeStaff = _dashboardService.GetActiveStaffToday();

                // KPI 1: Doanh thu & tăng trưởng so với kỳ trước
                TotalRevenueText = $"{current.TotalRevenue.ToString("N0", viCulture)}đ";
                UpdateRevenueGrowth(current.TotalRevenue, previous.TotalRevenue);

                // KPI 2: Lợi nhuận ước tính
                EstimatedProfitText = $"{current.EstimatedProfit.ToString("N0", viCulture)}đ";
                if (current.TotalRevenue > 0)
                {
                    decimal margin = Math.Round(current.EstimatedProfit * 100m / current.TotalRevenue, 1);
                    ProfitMarginText = $"Biên lợi nhuận: {margin:0.0}% (DT - Giá vốn)";
                }
                else
                {
                    ProfitMarginText = "Doanh thu - Giá vốn món";
                }

                // KPI 3: Số đơn hoàn thành
                CompletedOrdersText = $"{current.CompletedOrderCount:N0} đơn";
                CompletedOrdersSubText = FromDate.Date == ToDate.Date
                    ? $"Trong ngày {FromDate:dd/MM/yyyy}"
                    : $"Từ {FromDate:dd/MM} đến {ToDate:dd/MM/yyyy}";

                // KPI 4: Giá trị TB / đơn
                AverageOrderValueText = $"{Math.Round(current.AverageOrderValue, 0).ToString("N0", viCulture)}đ";
                AverageOrderSubText = current.CompletedOrderCount > 0
                    ? "Trung bình mỗi đơn hoàn thành"
                    : "Chưa có đơn thanh toán";

                // KPI 5: Số bàn đang có khách
                OccupiedTablesCount = current.OccupiedTablesCount;
                TotalTablesText = $" / {current.TotalTablesCount} bàn";
                OccupancyText = $"{current.OccupancyPercentage:0.0}% công suất quán";

                // Bảng Top sản phẩm bán chạy
                TopSellingProducts.Clear();
                foreach (var item in topProducts)
                {
                    TopSellingProducts.Add(item);
                }

                // Bảng Nhân sự trực ca hôm nay
                StaffOnDuty.Clear();
                foreach (var staff in activeStaff)
                {
                    StaffOnDuty.Add(staff);
                }

                int currentlyWorking = activeStaff.Count(a => !a.CheckOutTime.HasValue);
                ActiveStaffSummaryText = activeStaff.Count > 0
                    ? $"{currentlyWorking} đang trực / {activeStaff.Count} lượt"
                    : "0 lượt hôm nay";

                OnPropertyChanged(nameof(HasNoTopProducts));
                OnPropertyChanged(nameof(HasNoStaffOnDuty));
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                ResetMetricsOnError();
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                ResetMetricsOnError();
                SetStatusMessage("Không thể kết nối SQL Server để tải số liệu Dashboard. Vui lòng kiểm tra Database.", isError: true);
            }
            catch (Exception ex)
            {
                ResetMetricsOnError();
                SetStatusMessage($"Lỗi tải dữ liệu Dashboard: {ex.Message}", isError: true);
            }
        }

        private void UpdateRevenueGrowth(decimal currentRevenue, decimal previousRevenue)
        {
            if (previousRevenue > 0)
            {
                decimal growth = Math.Round((currentRevenue - previousRevenue) * 100m / previousRevenue, 1);
                if (growth > 0)
                {
                    IsRevenueGrowthPositive = true;
                    IsRevenueGrowthNegative = false;
                    RevenueGrowthText = $"+{growth:0.0}% so với kỳ trước";
                }
                else if (growth < 0)
                {
                    IsRevenueGrowthPositive = false;
                    IsRevenueGrowthNegative = true;
                    RevenueGrowthText = $"{growth:0.0}% so với kỳ trước";
                }
                else
                {
                    IsRevenueGrowthPositive = false;
                    IsRevenueGrowthNegative = false;
                    RevenueGrowthText = "0.0% so với kỳ trước";
                }
            }
            else if (currentRevenue > 0)
            {
                IsRevenueGrowthPositive = true;
                IsRevenueGrowthNegative = false;
                RevenueGrowthText = "Phát sinh doanh thu mới trong kỳ";
            }
            else
            {
                IsRevenueGrowthPositive = false;
                IsRevenueGrowthNegative = false;
                RevenueGrowthText = "Chưa có doanh thu trong kỳ";
            }
        }

        private void ResetMetricsOnError()
        {
            TotalRevenueText = "0đ";
            RevenueGrowthText = "--";
            IsRevenueGrowthPositive = false;
            IsRevenueGrowthNegative = false;
            EstimatedProfitText = "0đ";
            ProfitMarginText = "Doanh thu - Giá vốn món";
            CompletedOrdersText = "0 đơn";
            AverageOrderValueText = "0đ";
            OccupiedTablesCount = 0;
            TotalTablesText = " / 0 bàn";
            OccupancyText = "0.0% công suất quán";
            TopSellingProducts.Clear();
            StaffOnDuty.Clear();
            ActiveStaffSummaryText = "0 đang trực";
            OnPropertyChanged(nameof(HasNoTopProducts));
            OnPropertyChanged(nameof(HasNoStaffOnDuty));
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            UserSession.SessionChanged -= LoadData;
        }

        private void SetStatusMessage(string message, bool isError)
        {
            IsErrorMessage = isError;
            StatusMessage = message;
        }

        private void ClearStatusMessage()
        {
            IsErrorMessage = false;
            StatusMessage = string.Empty;
        }
    }
}
