using System.Windows;
using System.Windows.Controls;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views.UserControls
{
    /// <summary>
    /// Interaction logic for StaffManagementView.xaml (Quản lý nhân sự chủ quán)
    /// </summary>
    public partial class StaffManagementView : UserControl
    {
        public StaffManagementView()
        {
            InitializeComponent();
            DataContextChanged += StaffManagementView_DataContextChanged;
            Loaded += (_, _) =>
            {
                if (DataContext is StaffManagementViewModel vm)
                {
                    vm.LoadData();
                }
            };
        }

        private void StaffManagementView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is StaffManagementViewModel oldVm)
            {
                oldVm.PasswordCleared -= OnPasswordCleared;
            }

            if (e.NewValue is StaffManagementViewModel newVm)
            {
                newVm.PasswordCleared += OnPasswordCleared;
            }
        }

        private void FormPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is StaffManagementViewModel vm)
            {
                vm.FormPassword = FormPassword.Password;
            }
        }

        private void OnPasswordCleared()
        {
            if (!string.IsNullOrEmpty(FormPassword.Password))
            {
                FormPassword.Clear();
            }
        }
    }
}
