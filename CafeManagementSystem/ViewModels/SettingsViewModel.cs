using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;
using CafeManagementSystem.Services;
using CafeManagementSystem.Views;

namespace CafeManagementSystem.ViewModels
{
    /// <summary>
    /// ViewModel điều khiển màn hình Cài đặt & Đổi mật khẩu (SettingsView).
    /// </summary>
    public class SettingsViewModel : BaseViewModel
    {
        private readonly AuthenticationService _authService;

        private string _userInitials = "NV";
        private string _currentUserName = "Người dùng";
        private string _currentUserRole = Account.RoleStaff;

        private bool _isLightTheme = true;
        private bool _isDarkTheme;

        private bool _isEspressoAccent = true;
        private bool _isWalnutAccent;
        private bool _isLightBrownAccent;

        private bool _isSmallFont;
        private bool _isDefaultFont = true;
        private bool _isLargeFont;

        private string _currentPassword = string.Empty;
        private string _newPassword = string.Empty;
        private string _confirmPassword = string.Empty;

        public string UserInitials
        {
            get => _userInitials;
            set => SetProperty(ref _userInitials, value);
        }

        public string CurrentUserName
        {
            get => _currentUserName;
            set => SetProperty(ref _currentUserName, value);
        }

        public string CurrentUserRole
        {
            get => _currentUserRole;
            set => SetProperty(ref _currentUserRole, value);
        }

        public bool IsLightTheme
        {
            get => _isLightTheme;
            set => SetProperty(ref _isLightTheme, value);
        }

        public bool IsDarkTheme
        {
            get => _isDarkTheme;
            set => SetProperty(ref _isDarkTheme, value);
        }

        public bool IsEspressoAccent
        {
            get => _isEspressoAccent;
            set => SetProperty(ref _isEspressoAccent, value);
        }

        public bool IsWalnutAccent
        {
            get => _isWalnutAccent;
            set => SetProperty(ref _isWalnutAccent, value);
        }

        public bool IsLightBrownAccent
        {
            get => _isLightBrownAccent;
            set => SetProperty(ref _isLightBrownAccent, value);
        }

        public bool IsSmallFont
        {
            get => _isSmallFont;
            set => SetProperty(ref _isSmallFont, value);
        }

        public bool IsDefaultFont
        {
            get => _isDefaultFont;
            set => SetProperty(ref _isDefaultFont, value);
        }

        public bool IsLargeFont
        {
            get => _isLargeFont;
            set => SetProperty(ref _isLargeFont, value);
        }

        public string CurrentPassword
        {
            get => _currentPassword;
            set => SetProperty(ref _currentPassword, value);
        }

        public string NewPassword
        {
            get => _newPassword;
            set => SetProperty(ref _newPassword, value);
        }

        public string ConfirmPassword
        {
            get => _confirmPassword;
            set => SetProperty(ref _confirmPassword, value);
        }

        public event Action? PasswordsCleared;

        public ICommand LogoutCommand { get; }
        public ICommand ApplySettingsCommand { get; }
        public ICommand ChangePasswordCommand { get; }

        public SettingsViewModel() : this(new AuthenticationService())
        {
        }

        public SettingsViewModel(AuthenticationService authService)
        {
            _authService = authService;

            LogoutCommand = new RelayCommand(ExecuteLogout);
            ApplySettingsCommand = new RelayCommand(ExecuteApplySettings);
            ChangePasswordCommand = new RelayCommand(ExecuteChangePassword);

            RefreshUserInfo();
        }

        public void RefreshUserInfo()
        {
            Account? account = UserSession.CurrentAccount;
            if (account == null)
            {
                CurrentUserName = "Chưa đăng nhập";
                CurrentUserRole = "Guest";
                UserInitials = "GU";
                return;
            }

            CurrentUserName = string.IsNullOrWhiteSpace(account.DisplayName)
                ? account.Username
                : account.DisplayName;
            CurrentUserRole = account.IsOwner ? "Chủ quán (Owner)" : "Nhân viên (Staff)";
            UserInitials = BuildInitials(CurrentUserName);
        }

        private void ExecuteLogout()
        {
            MessageBoxResult confirm = MessageBox.Show(
                "Bạn có chắc chắn muốn đăng xuất khỏi hệ thống?",
                "Xác nhận đăng xuất",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            _authService.Logout();

            var loginWindow = new LoginWindow();
            loginWindow.Show();

            foreach (Window window in Application.Current.Windows.OfType<Window>().ToList())
            {
                if (window is OwnerMainWindow || window is StaffMainWindow)
                {
                    window.Close();
                }
            }
        }

        private void ExecuteApplySettings()
        {
            try
            {
                if (Application.Current?.Resources != null)
                {
                    string primaryHex = IsWalnutAccent
                        ? "#7A4B2F"
                        : IsLightBrownAccent
                            ? "#8B5E3C"
                            : "#4A2E1F";

                    Application.Current.Resources["PrimaryBrush"] =
                        new SolidColorBrush((Color)ColorConverter.ConvertFromString(primaryHex));

                    if (IsDarkTheme)
                    {
                        Application.Current.Resources["AppBackgroundBrush"] =
                            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E6D6C6"));
                    }
                    else
                    {
                        Application.Current.Resources["AppBackgroundBrush"] =
                            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F1EAE3"));
                    }
                }

                MessageBox.Show(
                    "Đã áp dụng cài đặt hiển thị.",
                    "Cài đặt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Không thể áp dụng cài đặt", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ExecuteChangePassword()
        {
            try
            {
                if (string.IsNullOrEmpty(CurrentPassword))
                {
                    throw new InvalidOperationException("Vui lòng nhập mật khẩu hiện tại.");
                }

                if (string.IsNullOrEmpty(NewPassword))
                {
                    throw new InvalidOperationException("Vui lòng nhập mật khẩu mới.");
                }

                if (!string.Equals(NewPassword, ConfirmPassword, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Xác nhận mật khẩu mới không khớp.");
                }

                _authService.ChangePassword(CurrentPassword, NewPassword);

                CurrentPassword = string.Empty;
                NewPassword = string.Empty;
                ConfirmPassword = string.Empty;
                PasswordsCleared?.Invoke();

                MessageBox.Show(
                    "Đổi mật khẩu thành công!",
                    "Thành công",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Không thể đổi mật khẩu", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static string BuildInitials(string name)
        {
            string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                return "NV";
            }

            if (parts.Length == 1)
            {
                return parts[0].Length >= 2
                    ? parts[0][..2].ToUpperInvariant()
                    : parts[0].ToUpperInvariant();
            }

            return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}";
        }
    }
}
