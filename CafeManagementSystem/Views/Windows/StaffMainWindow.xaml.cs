using System;
using System.Windows;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views
{
    /// <summary>
    /// Interaction logic for StaffMainWindow.xaml (Cửa sổ chính cho Nhân viên - Bán hàng &amp; Chấm công)
    /// </summary>
    public partial class StaffMainWindow : Window
    {
        public StaffMainWindow()
        {
            InitializeComponent();
            ClampToWorkArea();
            DataContext = new StaffMainViewModel();
            Closed += StaffMainWindow_Closed;
        }

        private void ClampToWorkArea()
        {
            Rect workArea = SystemParameters.WorkArea;
            if (workArea.Width > 0 && Width > workArea.Width - 16)
            {
                Width = Math.Max(MinWidth, workArea.Width - 16);
            }

            if (workArea.Height > 0 && Height > workArea.Height - 16)
            {
                Height = Math.Max(MinHeight, workArea.Height - 16);
            }
        }

        private void StaffMainWindow_Closed(object? sender, EventArgs e)
        {
            if (DataContext is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}
