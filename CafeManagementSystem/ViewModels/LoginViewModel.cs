using System;
using System.Windows;
using System.Windows.Input;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;
using CafeManagementSystem.Services;
using CafeManagementSystem.Views;

namespace CafeManagementSystem.ViewModels
{
    /// <summary>
    /// ViewModel điều khiển màn hình Đăng nhập / Đăng ký / Quên mật khẩu (LoginWindow).
    /// </summary>
    public class LoginViewModel : BaseViewModel
    {
        public const string ModeLogin = "Login";
        public const string ModeRegister = "Register";
        public const string ModeForgot = "Forgot";

        private readonly AuthenticationService _authService;

        private string _selectedRole = Account.RoleStaff;
        private string _registerRole = Account.RoleStaff;
        private string _currentMode = ModeLogin;

        private string _loginKey = string.Empty;
        private string _password = string.Empty;
        private string _errorMessage = string.Empty;

        private string _fullName = string.Empty;
        private string _email = string.Empty;
        private string _registerPassword = string.Empty;

        private string _forgotEmail = string.Empty;
        private string _newPassword = string.Empty;
        private string _confirmPassword = string.Empty;

        public string SelectedRole
        {
            get => _selectedRole;
            set
            {
                if (SetProperty(ref _selectedRole, value))
                {
                    OnPropertyChanged(nameof(IsStaffRole));
                    OnPropertyChanged(nameof(IsOwnerRole));
                }
            }
        }

        public bool IsStaffRole
        {
            get => string.Equals(_selectedRole, Account.RoleStaff, StringComparison.OrdinalIgnoreCase);
            set { if (value) SelectedRole = Account.RoleStaff; }
        }

        public bool IsOwnerRole
        {
            get => string.Equals(_selectedRole, Account.RoleOwner, StringComparison.OrdinalIgnoreCase);
            set { if (value) SelectedRole = Account.RoleOwner; }
        }

        public string RegisterRole
        {
            get => _registerRole;
            set
            {
                if (SetProperty(ref _registerRole, value))
                {
                    OnPropertyChanged(nameof(IsRegStaffRole));
                    OnPropertyChanged(nameof(IsRegOwnerRole));
                }
            }
        }

        public bool IsRegStaffRole
        {
            get => string.Equals(_registerRole, Account.RoleStaff, StringComparison.OrdinalIgnoreCase);
            set { if (value) RegisterRole = Account.RoleStaff; }
        }

        public bool IsRegOwnerRole
        {
            get => string.Equals(_registerRole, Account.RoleOwner, StringComparison.OrdinalIgnoreCase);
            set { if (value) RegisterRole = Account.RoleOwner; }
        }

        public string CurrentMode
        {
            get => _currentMode;
            set
            {
                if (SetProperty(ref _currentMode, value))
                {
                    OnPropertyChanged(nameof(IsLoginMode));
                    OnPropertyChanged(nameof(IsRegisterMode));
                    OnPropertyChanged(nameof(IsForgotMode));
                }
            }
        }

        public bool IsLoginMode => string.Equals(_currentMode, ModeLogin, StringComparison.OrdinalIgnoreCase);
        public bool IsRegisterMode => string.Equals(_currentMode, ModeRegister, StringComparison.OrdinalIgnoreCase);
        public bool IsForgotMode => string.Equals(_currentMode, ModeForgot, StringComparison.OrdinalIgnoreCase);

        public string LoginKey
        {
            get => _loginKey;
            set => SetProperty(ref _loginKey, value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        public string FullName
        {
            get => _fullName;
            set => SetProperty(ref _fullName, value);
        }

        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        public string RegisterPassword
        {
            get => _registerPassword;
            set => SetProperty(ref _registerPassword, value);
        }

        public string ForgotEmail
        {
            get => _forgotEmail;
            set => SetProperty(ref _forgotEmail, value);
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

        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                if (SetProperty(ref _errorMessage, value))
                {
                    OnPropertyChanged(nameof(HasError));
                }
            }
        }

        public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

        public event Action? LoginSucceeded;
        public event Action? PasswordsCleared;

        public ICommand SwitchRoleCommand { get; }
        public ICommand SwitchModeCommand { get; }
        public ICommand LoginCommand { get; }
        public ICommand RegisterCommand { get; }
        public ICommand ResetPasswordCommand { get; }

        public LoginViewModel() : this(new AuthenticationService())
        {
        }

        public LoginViewModel(AuthenticationService authService)
        {
            _authService = authService;

            SwitchRoleCommand = new RelayCommand(param =>
            {
                if (param is string role && !string.IsNullOrWhiteSpace(role))
                {
                    SelectedRole = role;
                    ErrorMessage = string.Empty;
                }
            });

            SwitchModeCommand = new RelayCommand(param =>
            {
                if (param is string mode && !string.IsNullOrWhiteSpace(mode))
                {
                    SwitchMode(mode);
                }
            });

            LoginCommand = new RelayCommand(ExecuteLogin);
            RegisterCommand = new RelayCommand(ExecuteRegister);
            ResetPasswordCommand = new RelayCommand(ExecuteResetPassword);
        }

        private void SwitchMode(string mode)
        {
            ErrorMessage = string.Empty;
            Password = string.Empty;
            RegisterPassword = string.Empty;
            NewPassword = string.Empty;
            ConfirmPassword = string.Empty;
            PasswordsCleared?.Invoke();

            CurrentMode = mode switch
            {
                ModeRegister => ModeRegister,
                ModeForgot => ModeForgot,
                _ => ModeLogin
            };
        }

        private void ExecuteLogin()
        {
            ErrorMessage = string.Empty;
            try
            {
                Account account = _authService.Login(LoginKey, Password, SelectedRole);

                Window nextWindow = account.IsOwner
                    ? new OwnerMainWindow()
                    : new StaffMainWindow();

                if (Application.Current != null)
                {
                    Application.Current.MainWindow = nextWindow;
                }

                nextWindow.Show();
                LoginSucceeded?.Invoke();
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
        }

        private void ExecuteRegister()
        {
            ErrorMessage = string.Empty;
            try
            {
                _authService.Register(FullName, Email, RegisterPassword, RegisterRole);

                MessageBox.Show(
                    "Tạo tài khoản thành công! Vui lòng đăng nhập.",
                    "Đăng ký thành công",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                string registeredEmail = Email.Trim().ToLowerInvariant();
                SelectedRole = RegisterRole;
                LoginKey = registeredEmail;
                FullName = string.Empty;
                Email = string.Empty;
                SwitchMode(ModeLogin);
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
        }

        private void ExecuteResetPassword()
        {
            ErrorMessage = string.Empty;
            try
            {
                if (!string.Equals(NewPassword, ConfirmPassword, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Mật khẩu xác nhận không khớp.");
                }

                _authService.ResetPassword(ForgotEmail, NewPassword);

                MessageBox.Show(
                    "Đặt lại mật khẩu thành công! Vui lòng đăng nhập bằng mật khẩu mới.",
                    "Thành công",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoginKey = ForgotEmail.Trim().ToLowerInvariant();
                ForgotEmail = string.Empty;
                SwitchMode(ModeLogin);
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
        }
    }
}
