using System.Windows;
using System.Windows.Controls;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views.UserControls
{
    /// <summary>
    /// Interaction logic for SettingsView.xaml (Cài đặt & Đổi mật khẩu)
    /// </summary>
    public partial class SettingsView : UserControl
    {
        public SettingsView()
        {
            InitializeComponent();
            DataContextChanged += SettingsView_DataContextChanged;
        }

        private void SettingsView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is SettingsViewModel oldVm)
            {
                oldVm.PasswordsCleared -= OnPasswordsCleared;
            }

            if (e.NewValue is SettingsViewModel newVm)
            {
                newVm.PasswordsCleared += OnPasswordsCleared;
                newVm.RefreshUserInfo();
            }
        }

        private void CurrentPasswordInputBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is SettingsViewModel vm)
            {
                vm.CurrentPassword = CurrentPasswordInputBox.Password;
            }
        }

        private void NewPasswordInputBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is SettingsViewModel vm)
            {
                vm.NewPassword = NewPasswordInputBox.Password;
            }
        }

        private void ConfirmPasswordInputBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is SettingsViewModel vm)
            {
                vm.ConfirmPassword = ConfirmPasswordInputBox.Password;
            }
        }

        private void OnPasswordsCleared()
        {
            CurrentPasswordInputBox.Clear();
            NewPasswordInputBox.Clear();
            ConfirmPasswordInputBox.Clear();
        }
    }
}
