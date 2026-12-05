using System.Windows;
using System.Windows.Controls;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views.UserControls
{
    /// <summary>
    /// Interaction logic for AttendanceView.xaml (Chấm công nhân viên)
    /// </summary>
    public partial class AttendanceView : UserControl
    {
        public AttendanceView()
        {
            InitializeComponent();
            Loaded += AttendanceView_Loaded;
        }

        private void AttendanceView_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is AttendanceViewModel vm)
            {
                vm.LoadData();
            }
        }
    }
}
