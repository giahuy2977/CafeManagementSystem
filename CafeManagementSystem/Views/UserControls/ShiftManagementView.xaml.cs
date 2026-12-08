using System.Windows.Controls;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views.UserControls
{
    /// <summary>
    /// Interaction logic for ShiftManagementView.xaml (Phân ca làm & Đối soát chấm công)
    /// </summary>
    public partial class ShiftManagementView : UserControl
    {
        public ShiftManagementView()
        {
            InitializeComponent();

            Loaded += (_, _) =>
            {
                if (DataContext is ShiftManagementViewModel vm)
                {
                    vm.LoadData();
                }
            };
        }
    }
}
