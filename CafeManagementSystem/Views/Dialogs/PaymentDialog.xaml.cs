using System;
using System.Windows;
using CafeManagementSystem.ViewModels;

namespace CafeManagementSystem.Views
{
    /// <summary>
    /// Interaction logic for PaymentDialog.xaml (Hộp thoại Xác nhận thanh toán)
    /// </summary>
    public partial class PaymentDialog : Window
    {
        private PaymentViewModel? _attachedViewModel;

        public PaymentDialog()
        {
            InitializeComponent();
            DataContextChanged += PaymentDialog_DataContextChanged;
            Closed += PaymentDialog_Closed;
        }

        private void PaymentDialog_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            DetachViewModel();

            if (e.NewValue is PaymentViewModel vm)
            {
                _attachedViewModel = vm;
                _attachedViewModel.RequestClose += OnRequestClose;
            }
        }

        private void OnRequestClose(bool dialogResult)
        {
            try
            {
                DialogResult = dialogResult;
            }
            catch (InvalidOperationException)
            {
                // Trường hợp mở bằng Show() thay vì ShowDialog()
            }

            Close();
        }

        private void PaymentDialog_Closed(object? sender, EventArgs e)
        {
            DetachViewModel();
        }

        private void DetachViewModel()
        {
            if (_attachedViewModel != null)
            {
                _attachedViewModel.RequestClose -= OnRequestClose;
                _attachedViewModel = null;
            }
        }
    }
}
