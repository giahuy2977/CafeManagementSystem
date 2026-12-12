using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views.UserControls
{
    /// <summary>
    /// Interaction logic for MenuView.xaml (Quản lý thực đơn &amp; Giá bán/Giá vốn)
    /// </summary>
    public partial class MenuView : UserControl
    {
        public MenuView()
        {
            InitializeComponent();
            DataContextChanged += MenuView_DataContextChanged;
            Loaded += MenuView_Loaded;
        }

        private void MenuView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is MenuViewModel oldVm)
            {
                oldVm.PropertyChanged -= ViewModel_PropertyChanged;
            }

            if (e.NewValue is MenuViewModel newVm)
            {
                newVm.PropertyChanged += ViewModel_PropertyChanged;
                SyncCostColumnVisibility(newVm.IsOwner);
            }
        }

        private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MenuViewModel.IsOwner) && sender is MenuViewModel vm)
            {
                SyncCostColumnVisibility(vm.IsOwner);
            }
        }

        private void MenuView_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MenuViewModel vm)
            {
                vm.LoadData();
                SyncCostColumnVisibility(vm.IsOwner);
            }
        }

        private void SyncCostColumnVisibility(bool isOwner)
        {
            // FR-13: Cột Giá vốn chỉ hiển thị với Chủ quán, ẩn hoàn toàn đối với Nhân viên
            ColCostPrice.Visibility = isOwner ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
