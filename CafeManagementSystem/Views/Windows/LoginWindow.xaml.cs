using System;
using System.Windows;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views
{
    /// <summary>
    /// Interaction logic for LoginWindow.xaml (Hỗ trợ 3 khung nội tuyến & Role Toggle)
    /// </summary>
    public partial class LoginWindow : Window
    {
        private readonly LoginViewModel _viewModel;

        public LoginWindow()
        {
            InitializeComponent();

            _viewModel = new LoginViewModel();
            _viewModel.LoginSucceeded += OnLoginSucceeded;
            _viewModel.PasswordsCleared += OnPasswordsCleared;
            DataContext = _viewModel;

            Closed += LoginWindow_Closed;
        }

        private void LoginWindow_Closed(object? sender, EventArgs e)
        {
            _viewModel.LoginSucceeded -= OnLoginSucceeded;
            _viewModel.PasswordsCleared -= OnPasswordsCleared;
        }

        private void OnLoginSucceeded()
        {
            Close();
        }

        private void OnPasswordsCleared()
        {
            TxtLoginPassword.Clear();
            TxtRegPassword.Clear();
            TxtForgotNewPassword.Clear();
            TxtForgotConfirmPassword.Clear();
        }

        private void TxtLoginPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.Password = TxtLoginPassword.Password;
        }

        private void TxtRegPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.RegisterPassword = TxtRegPassword.Password;
        }

        private void TxtForgotNewPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.NewPassword = TxtForgotNewPassword.Password;
        }

        private void TxtForgotConfirmPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.ConfirmPassword = TxtForgotConfirmPassword.Password;
        }
    }
}
