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
    /// ViewModel chính điều khiển giao diện Cửa sổ Chủ quán (OwnerMainWindow).
    /// Thuộc trách nhiệm của Gia Huy (Bước 1 - Lõi nền tảng &amp; 2 MainWindow)
    /// </summary>
    public class OwnerMainViewModel : BaseViewModel, IDisposable
    {
        private object? _currentView;
        private string _selectedTab = string.Empty;
        private string _displayName = "Chủ quán";
        private bool _disposed;

        // Cache các View để lưu giữ trạng thái khi chuyển tab
        private OwnerDashboardView? _dashboardView;
        private MenuView? _menuView;
        private InvoiceView? _invoiceView;
        private StaffManagementView? _staffView;
        private ShiftManagementView? _shiftView;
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
                    OnPropertyChanged(nameof(IsDashboardSelected));
                    OnPropertyChanged(nameof(IsMenuSelected));
                    OnPropertyChanged(nameof(IsInvoicesSelected));
                    OnPropertyChanged(nameof(IsStaffSelected));
                    OnPropertyChanged(nameof(IsShiftsSelected));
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
        public bool IsDashboardSelected => string.Equals(_selectedTab, "Dashboard", StringComparison.OrdinalIgnoreCase);
        public bool IsMenuSelected => string.Equals(_selectedTab, "Menu", StringComparison.OrdinalIgnoreCase);
        public bool IsInvoicesSelected => string.Equals(_selectedTab, "Invoices", StringComparison.OrdinalIgnoreCase);
        public bool IsStaffSelected => string.Equals(_selectedTab, "Staff", StringComparison.OrdinalIgnoreCase);
        public bool IsShiftsSelected => string.Equals(_selectedTab, "Shifts", StringComparison.OrdinalIgnoreCase);
        public bool IsSettingsSelected => string.Equals(_selectedTab, "Settings", StringComparison.OrdinalIgnoreCase);

        // Commands điều hướng
        public ICommand NavigateCommand { get; }
        public ICommand NavigateDashboardCommand { get; }
        public ICommand NavigateMenuCommand { get; }
        public ICommand NavigateInvoicesCommand { get; }
        public ICommand NavigateStaffCommand { get; }
        public ICommand NavigateShiftsCommand { get; }
        public ICommand NavigateSettingsCommand { get; }
        public ICommand LogoutCommand { get; }

        public OwnerMainViewModel()
        {
            UpdateDisplayNameFromSession();

            // Dùng method có tên để hủy đăng ký sạch sẽ khi cửa sổ đóng (chống rò rỉ event)
            UserSession.SessionChanged += OnSessionChanged;
            NavigationService.Instance.TabNavigationRequested += OnTabNavigationRequested;
            NavigationService.Instance.CurrentViewChanged += OnCurrentViewChanged;

            NavigateCommand = new RelayCommand(param =>
            {
                if (param is string tab) NavigateTo(tab);
            });

            NavigateDashboardCommand = new RelayCommand(() => NavigateTo("Dashboard"));
            NavigateMenuCommand = new RelayCommand(() => NavigateTo("Menu"));
            NavigateInvoicesCommand = new RelayCommand(() => NavigateTo("Invoices"));
            NavigateStaffCommand = new RelayCommand(() => NavigateTo("Staff"));
            NavigateShiftsCommand = new RelayCommand(() => NavigateTo("Shifts"));
            NavigateSettingsCommand = new RelayCommand(() => NavigateTo("Settings"));

            LogoutCommand = new RelayCommand(ExecuteLogout);

            NavigateTo("Dashboard");
        }

        private void OnSessionChanged()
        {
            UpdateDisplayNameFromSession();
        }

        private void UpdateDisplayNameFromSession()
        {
            DisplayName = UserSession.IsLoggedIn && !string.IsNullOrWhiteSpace(UserSession.DisplayName)
                ? UserSession.DisplayName
                : "Chủ quán";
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
                case "Dashboard":
                    _dashboardView ??= new OwnerDashboardView { DataContext = new OwnerDashboardViewModel() };
                    CurrentView = _dashboardView;
                    break;
                case "Menu":
                    _menuView ??= new MenuView { DataContext = new MenuViewModel() };
                    CurrentView = _menuView;
                    break;
                case "Invoices":
                    _invoiceView ??= new InvoiceView { DataContext = new InvoiceViewModel() };
                    CurrentView = _invoiceView;
                    break;
                case "Staff":
                    _staffView ??= new StaffManagementView { DataContext = new StaffManagementViewModel() };
                    CurrentView = _staffView;
                    break;
                case "Shifts":
                    _shiftView ??= new ShiftManagementView { DataContext = new ShiftManagementViewModel() };
                    CurrentView = _shiftView;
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
                "Bạn có chắc chắn muốn đăng xuất khỏi phân hệ Quản trị Chủ quán?",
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
                if (window is OwnerMainWindow)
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

            DisposeView(_dashboardView);
            DisposeView(_menuView);
            DisposeView(_invoiceView);
            DisposeView(_staffView);
            DisposeView(_shiftView);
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
