using System.Windows.Controls;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views.UserControls
{
    /// <summary>
    /// Interaction logic for OwnerDashboardView.xaml (Dashboard Tổng quan & Báo cáo Chủ quán)
    /// </summary>
    public partial class OwnerDashboardView : UserControl
    {
        public OwnerDashboardView()
        {
            InitializeComponent();

            Loaded += (_, _) =>
            {
                if (DataContext is OwnerDashboardViewModel vm)
                {
                    vm.LoadData();
                }
            };
        }
    }
}
