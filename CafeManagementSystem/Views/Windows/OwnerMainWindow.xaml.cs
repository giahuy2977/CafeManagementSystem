using System;
using System.Windows;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views
{
    /// <summary>
    /// Interaction logic for OwnerMainWindow.xaml (Cửa sổ chính cho Chủ quán - Tổng quan, Nhân sự, Ca làm)
    /// </summary>
    public partial class OwnerMainWindow : Window
    {
        public OwnerMainWindow()
        {
            InitializeComponent();
            ClampToWorkArea();
            DataContext = new OwnerMainViewModel();
            Closed += OwnerMainWindow_Closed;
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

        private void OwnerMainWindow_Closed(object? sender, EventArgs e)
        {
            if (DataContext is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}
