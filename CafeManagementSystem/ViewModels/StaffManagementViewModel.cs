using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;
using CafeManagementSystem.Services;

namespace CafeManagementSystem.ViewModels
{
    /// <summary>
    /// ViewModel điều khiển màn hình Quản lý nhân sự (StaffManagementView).
    /// </summary>
    public class StaffManagementViewModel : BaseViewModel
    {
        private readonly StaffService _staffService;

        private Account? _selectedStaff;
        private string _searchKeyword = string.Empty;
        private int _selectedStatusFilterIndex;

        private string _formStaffCode = string.Empty;
        private string _formDisplayName = string.Empty;
        private string _formEmail = string.Empty;
        private string _formPhone = string.Empty;
        private string _formHourlyRate = "25000";
        private int _formRoleIndex;
        private bool _formIsActive = true;
        private string _formPassword = string.Empty;

        public ObservableCollection<Account> StaffList { get; } = new();

        public Account? SelectedStaff
        {
            get => _selectedStaff;
            set
            {
                if (SetProperty(ref _selectedStaff, value))
                {
                    PopulateFormFromSelected(value);
                }
            }
        }

        public string SearchKeyword
        {
            get => _searchKeyword;
            set => SetProperty(ref _searchKeyword, value);
        }

        /// <summary>0: Tất cả trạng thái, 1: Đang hoạt động, 2: Đã khóa tài khoản</summary>
        public int SelectedStatusFilterIndex
        {
            get => _selectedStatusFilterIndex;
            set
            {
                if (SetProperty(ref _selectedStatusFilterIndex, value))
                {
                    ExecuteSearch();
                }
            }
        }

        public string FormStaffCode
        {
            get => _formStaffCode;
            set => SetProperty(ref _formStaffCode, value);
        }

        public string FormDisplayName
        {
            get => _formDisplayName;
            set => SetProperty(ref _formDisplayName, value);
        }

        public string FormEmail
        {
            get => _formEmail;
            set => SetProperty(ref _formEmail, value);
        }

        public string FormPhone
        {
            get => _formPhone;
            set => SetProperty(ref _formPhone, value);
        }

        public string FormHourlyRate
        {
            get => _formHourlyRate;
            set => SetProperty(ref _formHourlyRate, value);
        }

        /// <summary>0: Staff, 1: Owner</summary>
        public int FormRoleIndex
        {
            get => _formRoleIndex;
            set => SetProperty(ref _formRoleIndex, value);
        }

        public bool FormIsActive
        {
            get => _formIsActive;
            set => SetProperty(ref _formIsActive, value);
        }

        public string FormPassword
        {
            get => _formPassword;
            set => SetProperty(ref _formPassword, value);
        }

        public event Action? PasswordCleared;

        public ICommand SearchCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand AddStaffCommand { get; }
        public ICommand SaveStaffCommand { get; }
        public ICommand ToggleActiveCommand { get; }
        public ICommand ClearFormCommand { get; }

        public StaffManagementViewModel() : this(new StaffService())
        {
        }

        public StaffManagementViewModel(StaffService staffService)
        {
            _staffService = staffService;

            SearchCommand = new RelayCommand(ExecuteSearch);
            RefreshCommand = new RelayCommand(ExecuteRefresh);
            AddStaffCommand = new RelayCommand(ExecuteAddStaff);
            SaveStaffCommand = new RelayCommand(ExecuteSaveStaff, () => SelectedStaff != null);
            ToggleActiveCommand = new RelayCommand(ExecuteToggleActive, () => SelectedStaff != null);
            ClearFormCommand = new RelayCommand(ExecuteClearForm);

            LoadStaffList();
        }

        public void LoadData()
        {
            LoadStaffList();
        }

        private void LoadStaffList()
        {
            try
            {
                bool? isActiveFilter = SelectedStatusFilterIndex switch
                {
                    1 => true,
                    2 => false,
                    _ => null
                };

                var items = _staffService.SearchStaff(SearchKeyword, isActiveFilter);
                StaffList.Clear();
                foreach (Account item in items)
                {
                    StaffList.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi tải danh sách nhân sự", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ExecuteSearch()
        {
            LoadStaffList();
        }

        private void ExecuteRefresh()
        {
            SearchKeyword = string.Empty;
            SelectedStatusFilterIndex = 0;
            LoadStaffList();
        }

        private void ExecuteAddStaff()
        {
            try
            {
                decimal hourlyRate = ParseHourlyRate();
                var account = new Account
                {
                    DisplayName = FormDisplayName,
                    Email = FormEmail,
                    Phone = FormPhone,
                    HourlyRate = hourlyRate,
                    Role = FormRoleIndex == 1 ? Account.RoleOwner : Account.RoleStaff,
                    IsActive = FormIsActive
                };

                _staffService.CreateStaff(account, FormPassword);
                MessageBox.Show("Thêm nhân viên mới thành công.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                ExecuteClearForm();
                LoadStaffList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Không thể thêm nhân viên", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ExecuteSaveStaff()
        {
            if (SelectedStaff == null)
            {
                MessageBox.Show("Vui lòng chọn một nhân viên trong bảng để cập nhật.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                decimal hourlyRate = ParseHourlyRate();
                var account = new Account
                {
                    AccountId = SelectedStaff.AccountId,
                    DisplayName = FormDisplayName,
                    Email = FormEmail,
                    Phone = FormPhone,
                    HourlyRate = hourlyRate,
                    Role = FormRoleIndex == 1 ? Account.RoleOwner : Account.RoleStaff,
                    IsActive = FormIsActive
                };

                _staffService.UpdateStaff(account, FormPassword);
                MessageBox.Show("Cập nhật thông tin nhân viên thành công.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                FormPassword = string.Empty;
                PasswordCleared?.Invoke();
                LoadStaffList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Không thể cập nhật nhân viên", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ExecuteToggleActive()
        {
            if (SelectedStaff == null)
            {
                MessageBox.Show("Vui lòng chọn nhân viên cần khóa hoặc mở khóa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                bool nextState = _staffService.ToggleLock(SelectedStaff.AccountId);
                string statusText = nextState ? "Mở khóa tài khoản thành công." : "Đã khóa tài khoản nhân viên.";
                MessageBox.Show(statusText, "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadStaffList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Không thể đổi trạng thái", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ExecuteClearForm()
        {
            SelectedStaff = null;
            FormStaffCode = string.Empty;
            FormDisplayName = string.Empty;
            FormEmail = string.Empty;
            FormPhone = string.Empty;
            FormHourlyRate = "25000";
            FormRoleIndex = 0;
            FormIsActive = true;
            FormPassword = string.Empty;
            PasswordCleared?.Invoke();
        }

        private void PopulateFormFromSelected(Account? staff)
        {
            if (staff == null)
            {
                return;
            }

            FormStaffCode = staff.StaffCode;
            FormDisplayName = staff.DisplayName;
            FormEmail = staff.Email;
            FormPhone = staff.Phone ?? string.Empty;
            FormHourlyRate = staff.HourlyRate.ToString("0.##", CultureInfo.InvariantCulture);
            FormRoleIndex = staff.IsOwner ? 1 : 0;
            FormIsActive = staff.IsActive;
            FormPassword = string.Empty;
            PasswordCleared?.Invoke();
        }

        private decimal ParseHourlyRate()
        {
            if (!MoneyHelper.TryParseMoney(FormHourlyRate, out decimal rate, allowEmptyAsZero: false))
            {
                throw new InvalidOperationException("Mức lương theo giờ phải là số nguyên không âm hợp lệ (ví dụ: 28000 hoặc 28.000).");
            }

            return rate;
        }
    }
}
