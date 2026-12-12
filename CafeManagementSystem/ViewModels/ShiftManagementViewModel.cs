using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Data.SqlClient;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;
using CafeManagementSystem.Services;

namespace CafeManagementSystem.ViewModels
{
    public class ShiftTemplateOption
    {
        public string Label { get; }
        public string DefaultShiftName { get; }
        public string StartTimeText { get; }
        public string EndTimeText { get; }
        public bool IsCustom { get; }

        public ShiftTemplateOption(
            string label,
            string defaultShiftName,
            string startTimeText,
            string endTimeText,
            bool isCustom = false)
        {
            Label = label;
            DefaultShiftName = defaultShiftName;
            StartTimeText = startTimeText;
            EndTimeText = endTimeText;
            IsCustom = isCustom;
        }

        public override string ToString() => Label;
    }

    public class ShiftStatusOption
    {
        public string Value { get; }
        public string Label { get; }

        public ShiftStatusOption(string value, string label)
        {
            Value = value;
            Label = label;
        }

        public override string ToString() => Label;
    }

    public class StaffOption
    {
        public int? AccountId { get; }
        public string DisplayLabel { get; }

        public StaffOption(int? accountId, string displayLabel)
        {
            AccountId = accountId;
            DisplayLabel = displayLabel;
        }

        public override string ToString() => DisplayLabel;
    }

    /// <summary>
    /// ViewModel điều khiển màn hình Phân ca làm việc & Đối soát chấm công (ShiftManagementView).
    /// Thuộc trách nhiệm của Gia Huy (Bước 4: 04–06/12)
    /// </summary>
    public class ShiftManagementViewModel : BaseViewModel, IDisposable
    {
        private readonly ShiftService _shiftService;
        private readonly AttendanceService _attendanceService;
        private readonly Func<string, bool> _confirmDelete;
        private bool _disposed;

        private bool _isPopulatingForm;
        private bool _isMonthShiftFilter;

        // ===== Tab 1: Phân ca làm việc =====
        private DateTime _shiftFilterDate = DateTime.Today;
        private string _shiftRangeTitleText = "Lịch Phân Công Ca Trong Tuần";
        private WorkShift? _selectedShift;
        private StaffOption? _selectedFormStaff;
        private DateTime _formShiftDate = DateTime.Today;
        private ShiftTemplateOption? _selectedShiftTemplate;
        private string _formShiftName = "Ca Sáng";
        private string _formStartTimeText = "07:00";
        private string _formEndTimeText = "15:00";
        private ShiftStatusOption? _selectedFormStatus;
        private string _shiftStatusMessage = string.Empty;
        private bool _isShiftErrorMessage;

        // ===== Tab 2: Đối soát chấm công thực tế =====
        private DateTime _auditFromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        private DateTime _auditToDate = DateTime.Today;
        private StaffOption? _selectedAuditStaff;
        private string _auditTotalShiftsText = "0 ca";
        private string _auditTotalHoursText = "0.00 giờ";
        private string _auditTotalPayrollText = "Tổng chi phí tiền lương: 0đ";
        private string _auditStatusMessage = string.Empty;
        private bool _isAuditErrorMessage;

        public ObservableCollection<WorkShift> Shifts { get; } = new();
        public ObservableCollection<StaffOption> AssignableStaff { get; } = new();
        public ObservableCollection<ShiftTemplateOption> ShiftTemplates { get; } = new();
        public ObservableCollection<ShiftStatusOption> ShiftStatusOptions { get; } = new();

        public ObservableCollection<StaffOption> AuditStaffOptions { get; } = new();
        public ObservableCollection<Attendance> AuditRecords { get; } = new();

        public bool HasNoShifts => Shifts.Count == 0;
        public bool HasNoAuditRecords => AuditRecords.Count == 0;

        public DateTime ShiftFilterDate
        {
            get => _shiftFilterDate;
            set
            {
                if (SetProperty(ref _shiftFilterDate, value))
                {
                    _isMonthShiftFilter = false;
                    LoadShiftsSafely();
                }
            }
        }

        public string ShiftRangeTitleText
        {
            get => _shiftRangeTitleText;
            set => SetProperty(ref _shiftRangeTitleText, value);
        }

        public WorkShift? SelectedShift
        {
            get => _selectedShift;
            set
            {
                if (SetProperty(ref _selectedShift, value))
                {
                    OnPropertyChanged(nameof(HasSelectedShift));
                    PopulateFormFromSelectedShift(value);
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool HasSelectedShift => SelectedShift != null;

        public StaffOption? SelectedFormStaff
        {
            get => _selectedFormStaff;
            set => SetProperty(ref _selectedFormStaff, value);
        }

        public DateTime FormShiftDate
        {
            get => _formShiftDate;
            set => SetProperty(ref _formShiftDate, value);
        }

        public ShiftTemplateOption? SelectedShiftTemplate
        {
            get => _selectedShiftTemplate;
            set
            {
                if (SetProperty(ref _selectedShiftTemplate, value) && value != null && !_isPopulatingForm)
                {
                    if (!value.IsCustom)
                    {
                        FormShiftName = value.DefaultShiftName;
                        FormStartTimeText = value.StartTimeText;
                        FormEndTimeText = value.EndTimeText;
                    }
                    else if (string.IsNullOrWhiteSpace(FormShiftName))
                    {
                        FormShiftName = value.DefaultShiftName;
                    }
                }
            }
        }

        public string FormShiftName
        {
            get => _formShiftName;
            set => SetProperty(ref _formShiftName, value);
        }

        public string FormStartTimeText
        {
            get => _formStartTimeText;
            set => SetProperty(ref _formStartTimeText, value);
        }

        public string FormEndTimeText
        {
            get => _formEndTimeText;
            set => SetProperty(ref _formEndTimeText, value);
        }

        public ShiftStatusOption? SelectedFormStatus
        {
            get => _selectedFormStatus;
            set => SetProperty(ref _selectedFormStatus, value);
        }

        public string ShiftStatusMessage
        {
            get => _shiftStatusMessage;
            set
            {
                if (SetProperty(ref _shiftStatusMessage, value))
                {
                    OnPropertyChanged(nameof(HasShiftStatusMessage));
                }
            }
        }

        public bool IsShiftErrorMessage
        {
            get => _isShiftErrorMessage;
            set => SetProperty(ref _isShiftErrorMessage, value);
        }

        public bool HasShiftStatusMessage => !string.IsNullOrWhiteSpace(ShiftStatusMessage);

        public DateTime AuditFromDate
        {
            get => _auditFromDate;
            set => SetProperty(ref _auditFromDate, value);
        }

        public DateTime AuditToDate
        {
            get => _auditToDate;
            set => SetProperty(ref _auditToDate, value);
        }

        public StaffOption? SelectedAuditStaff
        {
            get => _selectedAuditStaff;
            set => SetProperty(ref _selectedAuditStaff, value);
        }

        public string AuditTotalShiftsText
        {
            get => _auditTotalShiftsText;
            set => SetProperty(ref _auditTotalShiftsText, value);
        }

        public string AuditTotalHoursText
        {
            get => _auditTotalHoursText;
            set => SetProperty(ref _auditTotalHoursText, value);
        }

        public string AuditTotalPayrollText
        {
            get => _auditTotalPayrollText;
            set => SetProperty(ref _auditTotalPayrollText, value);
        }

        public string AuditStatusMessage
        {
            get => _auditStatusMessage;
            set
            {
                if (SetProperty(ref _auditStatusMessage, value))
                {
                    OnPropertyChanged(nameof(HasAuditStatusMessage));
                }
            }
        }

        public bool IsAuditErrorMessage
        {
            get => _isAuditErrorMessage;
            set => SetProperty(ref _isAuditErrorMessage, value);
        }

        public bool HasAuditStatusMessage => !string.IsNullOrWhiteSpace(AuditStatusMessage);

        // ===== Commands =====
        public ICommand FilterShiftsCommand { get; }
        public ICommand FilterMonthShiftsCommand { get; }
        public ICommand AddShiftCommand { get; }
        public ICommand UpdateShiftCommand { get; }
        public ICommand DeleteShiftCommand { get; }
        public ICommand ResetFormCommand { get; }
        public ICommand FilterAuditCommand { get; }

        public ShiftManagementViewModel()
            : this(new ShiftService(), new AttendanceService(), null)
        {
        }

        public ShiftManagementViewModel(
            ShiftService shiftService,
            AttendanceService attendanceService,
            Func<string, bool>? confirmDelete = null)
        {
            _shiftService = shiftService;
            _attendanceService = attendanceService;
            _confirmDelete = confirmDelete ?? DefaultConfirmDelete;

            FilterShiftsCommand = new RelayCommand(() =>
            {
                _isMonthShiftFilter = false;
                LoadShiftsSafely();
            });
            FilterMonthShiftsCommand = new RelayCommand(() =>
            {
                _isMonthShiftFilter = true;
                LoadShiftsSafely();
            });
            AddShiftCommand = new RelayCommand(ExecuteAddShift);
            UpdateShiftCommand = new RelayCommand(ExecuteUpdateShift, () => HasSelectedShift);
            DeleteShiftCommand = new RelayCommand(ExecuteDeleteShift, () => HasSelectedShift);
            ResetFormCommand = new RelayCommand(ExecuteResetAndRefresh);
            FilterAuditCommand = new RelayCommand(LoadAuditSafely);

            InitializeStaticOptions();
            UserSession.SessionChanged += LoadData;
            LoadData();
        }

        private void InitializeStaticOptions()
        {
            ShiftTemplates.Clear();
            ShiftTemplates.Add(new ShiftTemplateOption("Ca Sáng (07:00 - 15:00)", "Ca Sáng", "07:00", "15:00"));
            ShiftTemplates.Add(new ShiftTemplateOption("Ca Chiều (15:00 - 23:00)", "Ca Chiều", "15:00", "23:00"));
            ShiftTemplates.Add(new ShiftTemplateOption("Ca Tối (18:00 - 23:00)", "Ca Tối", "18:00", "23:00"));
            ShiftTemplates.Add(new ShiftTemplateOption("Ca Tùy chỉnh (Part-time)", "Ca Tùy chỉnh", "08:00", "12:00", isCustom: true));

            ShiftStatusOptions.Clear();
            ShiftStatusOptions.Add(new ShiftStatusOption(WorkShift.StatusScheduled, "Đã phân ca (Scheduled)"));
            ShiftStatusOptions.Add(new ShiftStatusOption(WorkShift.StatusCompleted, "Hoàn thành (Completed)"));
            ShiftStatusOptions.Add(new ShiftStatusOption(WorkShift.StatusAbsent, "Vắng mặt (Absent)"));

            _isPopulatingForm = true;
            SelectedShiftTemplate = ShiftTemplates.FirstOrDefault();
            SelectedFormStatus = ShiftStatusOptions.FirstOrDefault();
            _isPopulatingForm = false;
        }

        public void LoadData()
        {
            ClearShiftStatusMessage();
            ClearAuditStatusMessage();

            try
            {
                LoadStaffOptions();
                LoadShifts();
                LoadAudit();
            }
            catch (UnauthorizedAccessException ex)
            {
                Shifts.Clear();
                AuditRecords.Clear();
                OnPropertyChanged(nameof(HasNoShifts));
                OnPropertyChanged(nameof(HasNoAuditRecords));
                UpdateAuditSummary(0, 0m, 0m);
                SetShiftStatusMessage(ex.Message, isError: true);
                SetAuditStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetShiftStatusMessage("Không thể kết nối SQL Server để tải dữ liệu phân ca. Vui lòng kiểm tra Database.", isError: true);
                SetAuditStatusMessage("Không thể kết nối SQL Server để tải bảng chấm công.", isError: true);
            }
            catch (Exception ex)
            {
                SetShiftStatusMessage($"Lỗi tải dữ liệu phân ca: {ex.Message}", isError: true);
                SetAuditStatusMessage($"Lỗi tải dữ liệu chấm công: {ex.Message}", isError: true);
            }
        }

        private void LoadStaffOptions()
        {
            int? previousFormAccountId = SelectedFormStaff?.AccountId;
            int? previousAuditAccountId = SelectedAuditStaff?.AccountId;

            var activeStaff = _shiftService.GetAssignableStaff();
            AssignableStaff.Clear();
            foreach (var staff in activeStaff)
            {
                AssignableStaff.Add(new StaffOption(staff.AccountId, $"{staff.DisplayName} ({staff.StaffCode})"));
            }

            SelectedFormStaff = AssignableStaff.FirstOrDefault(s => s.AccountId == previousFormAccountId)
                ?? AssignableStaff.FirstOrDefault();

            var allStaff = _shiftService.GetAllStaffForFilter();
            AuditStaffOptions.Clear();
            AuditStaffOptions.Add(new StaffOption(null, "Tất cả nhân viên"));
            foreach (var staff in allStaff)
            {
                AuditStaffOptions.Add(new StaffOption(staff.AccountId, $"{staff.DisplayName} ({staff.StaffCode})"));
            }

            SelectedAuditStaff = AuditStaffOptions.FirstOrDefault(s => s.AccountId == previousAuditAccountId)
                ?? AuditStaffOptions.FirstOrDefault();
        }

        private void LoadShiftsSafely()
        {
            ClearShiftStatusMessage();
            try
            {
                LoadShifts();
            }
            catch (UnauthorizedAccessException ex)
            {
                SetShiftStatusMessage(ex.Message, isError: true);
            }
            catch (ArgumentException ex)
            {
                SetShiftStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetShiftStatusMessage("Lỗi kết nối SQL Server khi lọc lịch phân ca.", isError: true);
            }
            catch (Exception ex)
            {
                SetShiftStatusMessage($"Lỗi tải lịch phân ca: {ex.Message}", isError: true);
            }
        }

        private void LoadShifts()
        {
            DateTime fromDate;
            DateTime toDate;

            if (_isMonthShiftFilter)
            {
                fromDate = new DateTime(ShiftFilterDate.Year, ShiftFilterDate.Month, 1);
                toDate = fromDate.AddMonths(1).AddDays(-1);
                ShiftRangeTitleText = $"Lịch Phân Công Ca Tháng {fromDate:MM/yyyy}";
            }
            else
            {
                (fromDate, toDate) = GetWeekRange(ShiftFilterDate);
                ShiftRangeTitleText = $"Lịch Phân Công Ca Tuần ({fromDate:dd/MM/yyyy} - {toDate:dd/MM/yyyy})";
            }

            var records = _shiftService.GetShifts(fromDate, toDate);
            Shifts.Clear();
            foreach (var shift in records)
            {
                Shifts.Add(shift);
            }

            OnPropertyChanged(nameof(HasNoShifts));
        }

        private void LoadAuditSafely()
        {
            ClearAuditStatusMessage();
            try
            {
                LoadAudit();
            }
            catch (UnauthorizedAccessException ex)
            {
                SetAuditStatusMessage(ex.Message, isError: true);
            }
            catch (ArgumentException ex)
            {
                SetAuditStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetAuditStatusMessage("Lỗi kết nối SQL Server khi lọc bảng đối soát chấm công.", isError: true);
            }
            catch (Exception ex)
            {
                SetAuditStatusMessage($"Lỗi tải bảng chấm công: {ex.Message}", isError: true);
            }
        }

        private void LoadAudit()
        {
            var records = _attendanceService.GetAllHistory(AuditFromDate, AuditToDate, SelectedAuditStaff?.AccountId);
            AuditRecords.Clear();
            foreach (var item in records)
            {
                AuditRecords.Add(item);
            }

            OnPropertyChanged(nameof(HasNoAuditRecords));
            int totalShifts = records.Count;
            decimal totalHours = records.Sum(x => x.WorkHours);
            decimal totalPayroll = records.Sum(x => x.ShiftWage);
            UpdateAuditSummary(totalShifts, totalHours, totalPayroll);
        }

        private void ExecuteAddShift()
        {
            ClearShiftStatusMessage();
            try
            {
                var shift = BuildShiftFromForm(workShiftId: 0);
                bool ok = _shiftService.CreateShift(shift);
                if (ok)
                {
                    ShiftFilterDate = shift.ShiftDate;
                    ResetFormInputsOnly();
                    LoadShifts();
                    SetShiftStatusMessage($"Đã thêm ca '{shift.ShiftName}' ngày {shift.ShiftDate:dd/MM/yyyy} thành công.", isError: false);
                }
                else
                {
                    SetShiftStatusMessage("Không thể thêm ca làm việc. Vui lòng thử lại.", isError: true);
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is UnauthorizedAccessException)
            {
                SetShiftStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetShiftStatusMessage("Lỗi kết nối SQL Server khi thêm ca làm việc.", isError: true);
            }
            catch (Exception ex)
            {
                SetShiftStatusMessage($"Lỗi thêm ca làm việc: {ex.Message}", isError: true);
            }
        }

        private void ExecuteUpdateShift()
        {
            if (SelectedShift == null)
            {
                SetShiftStatusMessage("Vui lòng chọn một ca làm việc trong bảng để cập nhật.", isError: true);
                return;
            }

            ClearShiftStatusMessage();
            try
            {
                var shift = BuildShiftFromForm(SelectedShift.WorkShiftId);
                bool ok = _shiftService.UpdateShift(shift);
                if (ok)
                {
                    ShiftFilterDate = shift.ShiftDate;
                    LoadShifts();
                    SelectedShift = Shifts.FirstOrDefault(s => s.WorkShiftId == shift.WorkShiftId);
                    SetShiftStatusMessage($"Đã cập nhật ca '{shift.ShiftName}' thành công.", isError: false);
                }
                else
                {
                    SetShiftStatusMessage("Không tìm thấy ca làm việc cần cập nhật.", isError: true);
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is UnauthorizedAccessException)
            {
                SetShiftStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetShiftStatusMessage("Lỗi kết nối SQL Server khi cập nhật ca làm việc.", isError: true);
            }
            catch (Exception ex)
            {
                SetShiftStatusMessage($"Lỗi cập nhật ca làm việc: {ex.Message}", isError: true);
            }
        }

        private void ExecuteDeleteShift()
        {
            if (SelectedShift == null)
            {
                SetShiftStatusMessage("Vui lòng chọn ca làm việc cần xóa.", isError: true);
                return;
            }

            string prompt = $"Bạn có chắc chắn muốn xóa ca '{SelectedShift.ShiftName}' ngày {SelectedShift.ShiftDateText} của nhân viên {SelectedShift.StaffName}?";
            if (!_confirmDelete(prompt))
            {
                return;
            }

            ClearShiftStatusMessage();
            try
            {
                int idToDelete = SelectedShift.WorkShiftId;
                bool ok = _shiftService.DeleteShift(idToDelete);
                if (ok)
                {
                    ResetFormInputsOnly();
                    LoadShifts();
                    LoadAudit();
                    SetShiftStatusMessage("Đã xóa ca làm việc thành công.", isError: false);
                }
                else
                {
                    SetShiftStatusMessage("Không thể xóa ca làm việc. Vui lòng thử lại.", isError: true);
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is UnauthorizedAccessException)
            {
                SetShiftStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetShiftStatusMessage("Lỗi kết nối SQL Server khi xóa ca làm việc.", isError: true);
            }
            catch (Exception ex)
            {
                SetShiftStatusMessage($"Lỗi xóa ca làm việc: {ex.Message}", isError: true);
            }
        }

        private void ExecuteResetAndRefresh()
        {
            ResetFormInputsOnly();
            LoadData();
        }

        private void ResetFormInputsOnly()
        {
            _isPopulatingForm = true;
            SelectedShift = null;
            SelectedFormStaff = AssignableStaff.FirstOrDefault();
            FormShiftDate = DateTime.Today;
            SelectedShiftTemplate = ShiftTemplates.FirstOrDefault();
            FormShiftName = "Ca Sáng";
            FormStartTimeText = "07:00";
            FormEndTimeText = "15:00";
            SelectedFormStatus = ShiftStatusOptions.FirstOrDefault();
            _isPopulatingForm = false;
        }

        private void PopulateFormFromSelectedShift(WorkShift? shift)
        {
            if (shift == null) return;

            _isPopulatingForm = true;
            try
            {
                SelectedFormStaff = AssignableStaff.FirstOrDefault(s => s.AccountId == shift.AccountId)
                    ?? SelectedFormStaff;
                FormShiftDate = shift.ShiftDate;
                FormShiftName = shift.ShiftName;
                FormStartTimeText = shift.StartTimeText;
                FormEndTimeText = shift.EndTimeText;
                SelectedFormStatus = ShiftStatusOptions.FirstOrDefault(s => s.Value == shift.Status)
                    ?? ShiftStatusOptions.FirstOrDefault();

                var matchingTemplate = ShiftTemplates.FirstOrDefault(t =>
                    !t.IsCustom
                    && string.Equals(t.DefaultShiftName, shift.ShiftName, StringComparison.OrdinalIgnoreCase)
                    && t.StartTimeText == shift.StartTimeText
                    && t.EndTimeText == shift.EndTimeText);

                SelectedShiftTemplate = matchingTemplate ?? ShiftTemplates.LastOrDefault();
            }
            finally
            {
                _isPopulatingForm = false;
            }
        }

        private WorkShift BuildShiftFromForm(int workShiftId)
        {
            if (SelectedFormStaff == null || !SelectedFormStaff.AccountId.HasValue)
            {
                throw new ArgumentException("Vui lòng chọn nhân viên phụ trách ca làm.");
            }

            if (!TryParseTime(FormStartTimeText, out TimeSpan startTime))
            {
                throw new ArgumentException("Giờ bắt đầu không hợp lệ. Vui lòng nhập theo định dạng HH:mm (ví dụ: 07:00).");
            }

            if (!TryParseTime(FormEndTimeText, out TimeSpan endTime))
            {
                throw new ArgumentException("Giờ kết thúc không hợp lệ. Vui lòng nhập theo định dạng HH:mm (ví dụ: 15:00).");
            }

            return new WorkShift
            {
                WorkShiftId = workShiftId,
                AccountId = SelectedFormStaff.AccountId.Value,
                ShiftName = FormShiftName?.Trim() ?? string.Empty,
                ShiftDate = FormShiftDate.Date,
                StartTime = startTime,
                EndTime = endTime,
                Status = SelectedFormStatus?.Value ?? WorkShift.StatusScheduled
            };
        }

        private void UpdateAuditSummary(int totalShifts, decimal totalHours, decimal totalPayroll)
        {
            var viCulture = CultureInfo.GetCultureInfo("vi-VN");
            AuditTotalShiftsText = $"{totalShifts} ca";
            AuditTotalHoursText = $"{totalHours:N2} giờ";
            AuditTotalPayrollText = $"Tổng chi phí tiền lương: {totalPayroll.ToString("N0", viCulture)}đ";
        }

        private void SetShiftStatusMessage(string message, bool isError)
        {
            IsShiftErrorMessage = isError;
            ShiftStatusMessage = message;
        }

        private void ClearShiftStatusMessage()
        {
            IsShiftErrorMessage = false;
            ShiftStatusMessage = string.Empty;
        }

        private void SetAuditStatusMessage(string message, bool isError)
        {
            IsAuditErrorMessage = isError;
            AuditStatusMessage = message;
        }

        private void ClearAuditStatusMessage()
        {
            IsAuditErrorMessage = false;
            AuditStatusMessage = string.Empty;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            UserSession.SessionChanged -= LoadData;
        }

        private static (DateTime WeekStart, DateTime WeekEnd) GetWeekRange(DateTime date)
        {
            int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            DateTime monday = date.Date.AddDays(-diff);
            DateTime sunday = monday.AddDays(6);
            return (monday, sunday);
        }

        private static bool TryParseTime(string? text, out TimeSpan result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(text)) return false;

            string[] formats = { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss", @"h\:mm\:ss" };
            if (!TimeSpan.TryParseExact(text.Trim(), formats, CultureInfo.InvariantCulture, out result))
            {
                return false;
            }

            return result >= TimeSpan.Zero && result < TimeSpan.FromDays(1);
        }

        private static bool DefaultConfirmDelete(string message)
        {
            return MessageBox.Show(
                message,
                "Xác nhận xóa ca làm việc",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) == MessageBoxResult.Yes;
        }
    }
}
