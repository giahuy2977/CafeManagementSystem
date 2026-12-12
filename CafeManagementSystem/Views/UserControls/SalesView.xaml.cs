using System.Windows;
using System.Windows.Controls;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views.UserControls
{
    /// <summary>
    /// Interaction logic for SalesView.xaml (Màn hình POS bán hàng 3 cột)
    /// </summary>
    public partial class SalesView : UserControl
    {
        public SalesView()
        {
            InitializeComponent();
            Loaded += SalesView_Loaded;
        }

        private void SalesView_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is SalesViewModel vm)
            {
                vm.RefreshCatalogAndTables();
            }
        }
    }
}
