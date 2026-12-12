using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Services;
using CafeManagementSystem.Views;
using CafeManagementSystem.Views.UserControls;
using UserSession = CafeManagementSystem.Helpers.UserSession;

namespace CafeManagementSystem.ViewModels
{
    /// <summary>
    /// ViewModel chính điều khiển giao diện Cửa sổ Nhân viên (StaffMainWindow).
    /// Thuộc trách nhiệm của Gia Huy (Bước 1 - Lõi nền tảng &amp; 2 MainWindow)
    /// </summary>
    public class StaffMainViewModel : BaseViewModel, IDisposable
    {
        private object? _currentView;
        private string _selectedTab = string.Empty;
        private string _displayName = "Nhân viên";
        private bool _disposed;

        // Cache các View để lưu giữ trạng thái POS và dữ liệu khi chuyển tab
        private SalesView? _salesView;
        private MenuView? _menuView;
        private InvoiceView? _invoiceView;
        private AttendanceView? _attendanceView;
        private SettingsView? _settingsView;

        public object? CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView, value);
        }

        public string SelectedTab
        {
            get => _selectedTab;
            set
            {
                if (SetProperty(ref _selectedTab, value))
                {
                    OnPropertyChanged(nameof(IsSalesSelected));
                    OnPropertyChanged(nameof(IsMenuSelected));
                    OnPropertyChanged(nameof(IsInvoicesSelected));
                    OnPropertyChanged(nameof(IsAttendanceSelected));
                    OnPropertyChanged(nameof(IsSettingsSelected));
                }
            }
        }

        public string DisplayName
        {
            get => _displayName;
            set => SetProperty(ref _displayName, value);
        }

        // Thuộc tính OneWay Binding cho trạng thái Active của RadioButton trên Sidebar
        public bool IsSalesSelected => string.Equals(_selectedTab, "Sales", StringComparison.OrdinalIgnoreCase);
        public bool IsMenuSelected => string.Equals(_selectedTab, "Menu", StringComparison.OrdinalIgnoreCase);
        public bool IsInvoicesSelected => string.Equals(_selectedTab, "Invoices", StringComparison.OrdinalIgnoreCase);
        public bool IsAttendanceSelected => string.Equals(_selectedTab, "Attendance", StringComparison.OrdinalIgnoreCase);
        public bool IsSettingsSelected => string.Equals(_selectedTab, "Settings", StringComparison.OrdinalIgnoreCase);

        // Commands điều hướng
        public ICommand NavigateCommand { get; }
        public ICommand NavigateSalesCommand { get; }
        public ICommand NavigateMenuCommand { get; }
        public ICommand NavigateInvoicesCommand { get; }
        public ICommand NavigateAttendanceCommand { get; }
        public ICommand NavigateSettingsCommand { get; }
        public ICommand NavigateDashboardCommand { get; }
        public ICommand LogoutCommand { get; }

        public StaffMainViewModel()
        {
            UpdateDisplayNameFromSession();

            UserSession.SessionChanged += OnSessionChanged;
            NavigationService.Instance.TabNavigationRequested += OnTabNavigationRequested;
            NavigationService.Instance.CurrentViewChanged += OnCurrentViewChanged;

            NavigateCommand = new RelayCommand(param =>
            {
                if (param is string tab) NavigateTo(tab);
            });

            NavigateSalesCommand = new RelayCommand(() => NavigateTo("Sales"));
            NavigateMenuCommand = new RelayCommand(() => NavigateTo("Menu"));
            NavigateInvoicesCommand = new RelayCommand(() => NavigateTo("Invoices"));
            NavigateAttendanceCommand = new RelayCommand(() => NavigateTo("Attendance"));
            NavigateSettingsCommand = new RelayCommand(() => NavigateTo("Settings"));
            NavigateDashboardCommand = new RelayCommand(() => NavigateTo("Sales"));

            LogoutCommand = new RelayCommand(ExecuteLogout);

            NavigateTo("Sales");
        }

        private void OnSessionChanged()
        {
            UpdateDisplayNameFromSession();
        }

        private void UpdateDisplayNameFromSession()
        {
            DisplayName = UserSession.IsLoggedIn && !string.IsNullOrWhiteSpace(UserSession.DisplayName)
                ? UserSession.DisplayName
                : "Nhân viên";
        }

        private void OnTabNavigationRequested(string tab)
        {
            if (!string.IsNullOrWhiteSpace(tab))
            {
                NavigateTo(tab);
            }
        }

        private void OnCurrentViewChanged(object? view)
        {
            if (view != null && !ReferenceEquals(_currentView, view))
            {
                CurrentView = view;
            }
        }

        public void NavigateTo(string tab)
        {
            SelectedTab = tab;
            switch (tab)
            {
                case "Sales":
                    _salesView ??= new SalesView { DataContext = new SalesViewModel() };
                    CurrentView = _salesView;
                    break;
                case "Menu":
                    _menuView ??= new MenuView { DataContext = new MenuViewModel() };
                    CurrentView = _menuView;
                    break;
                case "Invoices":
                    _invoiceView ??= new InvoiceView { DataContext = new InvoiceViewModel() };
                    CurrentView = _invoiceView;
                    break;
                case "Attendance":
                    _attendanceView ??= new AttendanceView { DataContext = new AttendanceViewModel() };
                    CurrentView = _attendanceView;
                    break;
                case "Settings":
                    _settingsView ??= new SettingsView { DataContext = new SettingsViewModel() };
                    CurrentView = _settingsView;
                    break;
            }

            if (CurrentView != null)
            {
                NavigationService.Instance.NavigateTo(CurrentView);
            }
        }

        private void ExecuteLogout()
        {
            var result = MessageBox.Show(
                "Bạn có chắc chắn muốn đăng xuất khỏi phân hệ Nhân viên?",
                "Xác nhận đăng xuất",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            Dispose();
            UserSession.ClearSession();

            var loginWindow = new LoginWindow();
            if (Application.Current != null)
            {
                Application.Current.MainWindow = loginWindow;
            }

            loginWindow.Show();

            foreach (Window window in Application.Current?.Windows.OfType<Window>().ToList() ?? Enumerable.Empty<Window>())
            {
                if (window is StaffMainWindow)
                {
                    window.Close();
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            UserSession.SessionChanged -= OnSessionChanged;
            NavigationService.Instance.TabNavigationRequested -= OnTabNavigationRequested;
            NavigationService.Instance.CurrentViewChanged -= OnCurrentViewChanged;

            DisposeView(_salesView);
            DisposeView(_menuView);
            DisposeView(_invoiceView);
            DisposeView(_attendanceView);
            DisposeView(_settingsView);
        }

        private static void DisposeView(FrameworkElement? view)
        {
            if (view?.DataContext is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}
