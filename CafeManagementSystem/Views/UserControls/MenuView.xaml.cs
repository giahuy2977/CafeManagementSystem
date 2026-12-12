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
            Loaded += MenuView_Loaded;
        }

        private void MenuView_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MenuViewModel vm)
            {
                vm.LoadData();
            }
        }
    }
}
