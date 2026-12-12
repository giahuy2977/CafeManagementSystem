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
    public class MonthFilterOption
    {
        public int Month { get; }
        public int Year { get; }
        public string Label { get; }

        public MonthFilterOption(int month, int year)
        {
            Month = month;
            Year = year;
            Label = $"Tháng {month:D2}/{year}";
        }

        public override string ToString() => Label;
    }

    /// <summary>
    /// ViewModel điều khiển màn hình Chấm công nhân viên (AttendanceView).
    /// Thuộc trách nhiệm của Gia Huy (Bước 4: 01–03/12)
    /// </summary>
    public class AttendanceViewModel : BaseViewModel, IDisposable
    {
        private readonly AttendanceService _attendanceService;
        private int _currentAccountId;
        private decimal _hourlyRate;
        private bool _disposed;

        private string _currentDateText = string.Empty;
        private string _todayShiftText = "Ca hôm nay: Đang kiểm tra...";
        private string _shiftStatusText = "Chưa vào ca";
        private bool _isCheckedIn;
        private string _noteInput = string.Empty;
        private string _statusMessage = string.Empty;
        private bool _isErrorMessage;
        private MonthFilterOption? _selectedMonth;
        private string _totalShiftCountText = "0 ca";
        private string _totalWorkHoursText = "0.00 giờ";
        private string _estimatedSalaryText = "Lương tạm tính (0đ/h): 0đ";

        public ObservableCollection<MonthFilterOption> MonthOptions { get; } = new();
        public ObservableCollection<Attendance> AttendanceHistory { get; } = new();

        public bool HasNoHistory => AttendanceHistory.Count == 0;

        public string CurrentDateText
        {
            get => _currentDateText;
            set => SetProperty(ref _currentDateText, value);
        }

        public string TodayShiftText
        {
            get => _todayShiftText;
            set => SetProperty(ref _todayShiftText, value);
        }

        public string ShiftStatusText
        {
            get => _shiftStatusText;
            set => SetProperty(ref _shiftStatusText, value);
        }

        public bool IsCheckedIn
        {
            get => _isCheckedIn;
            set
            {
                if (SetProperty(ref _isCheckedIn, value))
                {
                    OnPropertyChanged(nameof(CanCheckIn));
                    OnPropertyChanged(nameof(CanCheckOut));
                }
            }
        }

        public bool CanCheckIn => !IsCheckedIn;
        public bool CanCheckOut => IsCheckedIn;

        public string NoteInput
        {
            get => _noteInput;
            set => SetProperty(ref _noteInput, value);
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

        public MonthFilterOption? SelectedMonth
        {
            get => _selectedMonth;
            set
            {
                if (SetProperty(ref _selectedMonth, value) && value != null)
                {
                    LoadHistorySafely();
                }
            }
        }

        public string TotalShiftCountText
        {
            get => _totalShiftCountText;
            set => SetProperty(ref _totalShiftCountText, value);
        }

        public string TotalWorkHoursText
        {
            get => _totalWorkHoursText;
            set => SetProperty(ref _totalWorkHoursText, value);
        }

        public string EstimatedSalaryText
        {
            get => _estimatedSalaryText;
            set => SetProperty(ref _estimatedSalaryText, value);
        }

        public ICommand CheckInCommand { get; }
        public ICommand CheckOutCommand { get; }
        public ICommand RefreshCommand { get; }

        public AttendanceViewModel()
            : this(new AttendanceService())
        {
        }

        public AttendanceViewModel(AttendanceService attendanceService)
        {
            _attendanceService = attendanceService;

            CheckInCommand = new RelayCommand(ExecuteCheckIn, () => CanCheckIn);
            CheckOutCommand = new RelayCommand(ExecuteCheckOut, () => CanCheckOut);
            RefreshCommand = new RelayCommand(LoadData);

            InitializeMonthOptions();
            UserSession.SessionChanged += LoadData;
            LoadData();
        }

        private void InitializeMonthOptions()
        {
            MonthOptions.Clear();
            DateTime today = DateTime.Today;
            for (int i = 0; i < 6; i++)
            {
                DateTime m = today.AddMonths(-i);
                MonthOptions.Add(new MonthFilterOption(m.Month, m.Year));
            }
            _selectedMonth = MonthOptions.FirstOrDefault();
            OnPropertyChanged(nameof(SelectedMonth));
        }

        public void LoadData()
        {
            CurrentDateText = $"Hôm nay: {GetVietnameseDayOfWeek(DateTime.Today.DayOfWeek)}, {DateTime.Today:dd/MM/yyyy}";
            ClearStatusMessage();

            try
            {
                _currentAccountId = _attendanceService.ResolveCurrentStaffAccountId();
                if (_currentAccountId <= 0)
                {
                    TodayShiftText = "Ca hôm nay: Chưa có tài khoản nhân viên";
                    ShiftStatusText = "Chưa xác định nhân viên";
                    IsCheckedIn = false;
                    AttendanceHistory.Clear();
                    OnPropertyChanged(nameof(HasNoHistory));
                    UpdateSummary(0, 0m);
                    return;
                }

                _hourlyRate = _attendanceService.GetHourlyRate(_currentAccountId);

                WorkShift? todayShift = _attendanceService.GetTodayShift(_currentAccountId);
                TodayShiftText = todayShift != null
                    ? $"Ca hôm nay: {todayShift.ShiftName} ({todayShift.StartTime:hh\\:mm} - {todayShift.EndTime:hh\\:mm})"
                    : "Ca hôm nay: Chưa phân ca";

                Attendance? openAttendance = _attendanceService.GetOpenAttendance(_currentAccountId);
                if (openAttendance != null)
                {
                    IsCheckedIn = true;
                    ShiftStatusText = $"Đang trong ca làm (Vào ca lúc {openAttendance.CheckInTime:HH:mm})";
                }
                else
                {
                    IsCheckedIn = false;
                    ShiftStatusText = "Chưa vào ca";
                }

                LoadHistory();
            }
            catch (SqlException)
            {
                SetStatusMessage("Không thể kết nối SQL Server để tải dữ liệu chấm công. Vui lòng kiểm tra Database.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi tải dữ liệu chấm công: {ex.Message}", isError: true);
            }
        }

        private void LoadHistorySafely()
        {
            try
            {
                LoadHistory();
            }
            catch (SqlException)
            {
                SetStatusMessage("Không thể tải lịch sử chấm công từ SQL Server.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi tải lịch sử: {ex.Message}", isError: true);
            }
        }

        private void LoadHistory()
        {
            if (_currentAccountId <= 0 || SelectedMonth == null) return;

            var records = _attendanceService.GetMyHistory(_currentAccountId, SelectedMonth.Month, SelectedMonth.Year);
            AttendanceHistory.Clear();
            foreach (var item in records)
            {
                AttendanceHistory.Add(item);
            }

            OnPropertyChanged(nameof(HasNoHistory));
            int completedOrTotalShifts = records.Count;
            decimal totalHours = records.Sum(x => x.WorkHours);
            UpdateSummary(completedOrTotalShifts, totalHours);
        }

        private void ExecuteCheckIn()
        {
            try
            {
                _currentAccountId = _attendanceService.ResolveCurrentStaffAccountId();
                bool ok = _attendanceService.CheckIn(_currentAccountId, NoteInput);
                if (ok)
                {
                    NoteInput = string.Empty;
                    LoadData();
                    SetStatusMessage("Check-in vào ca thành công.", isError: false);
                }
                else
                {
                    SetStatusMessage("Không thể ghi nhận Check-in. Vui lòng thử lại.", isError: true);
                }
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi Check-in.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi Check-in: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ExecuteCheckOut()
        {
            try
            {
                _currentAccountId = _attendanceService.ResolveCurrentStaffAccountId();
                decimal hours = _attendanceService.CheckOut(_currentAccountId);
                LoadData();
                SetStatusMessage($"Check-out tan ca thành công. Tổng giờ ca này: {hours:N2} giờ.", isError: false);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi Check-out.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi Check-out: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void UpdateSummary(int shiftCount, decimal totalHours)
        {
            var viCulture = CultureInfo.GetCultureInfo("vi-VN");
            TotalShiftCountText = $"{shiftCount} ca";
            TotalWorkHoursText = $"{totalHours.ToString("N2", viCulture)} giờ";

            decimal salary = Math.Round(totalHours * _hourlyRate, 0);
            string rateStr = _hourlyRate.ToString("N0", viCulture);
            string salaryStr = salary.ToString("N0", viCulture);
            EstimatedSalaryText = $"Lương tạm tính ({rateStr}đ/h): {salaryStr}đ";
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

        private static string GetVietnameseDayOfWeek(DayOfWeek dayOfWeek) => dayOfWeek switch
        {
            DayOfWeek.Monday => "Thứ Hai",
            DayOfWeek.Tuesday => "Thứ Ba",
            DayOfWeek.Wednesday => "Thứ Tư",
            DayOfWeek.Thursday => "Thứ Năm",
            DayOfWeek.Friday => "Thứ Sáu",
            DayOfWeek.Saturday => "Thứ Bảy",
            DayOfWeek.Sunday => "Chủ Nhật",
            _ => string.Empty
        };
    }
}
