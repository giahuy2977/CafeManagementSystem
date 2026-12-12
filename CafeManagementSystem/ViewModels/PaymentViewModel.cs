using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;
using CafeManagementSystem.Services;
using Microsoft.Data.SqlClient;

namespace CafeManagementSystem.ViewModels
{
    /// <summary>
    /// ViewModel điều khiển hộp thoại Xác nhận Thanh toán (PaymentDialog).
    /// Tính tiền thừa (nếu khách thanh toán tiền mặt), gọi OrderService.CompletePayment() chốt SqlTransaction
    /// và thông báo SalesViewModel làm mới danh sách bàn.
    /// </summary>
    public class PaymentViewModel : BaseViewModel
    {
        private readonly OrderService _orderService;
        private readonly Action? _onPaymentCompleted;

        private bool _isCashPayment = true;
        private string _customerCashInput = "0";
        private decimal _changeAmount;
        private bool _isCashInsufficient;
        private string _statusMessage = string.Empty;
        private bool _isErrorMessage;
        private bool _isPaymentCompleted;

        public Order CurrentOrder { get; }
        public ObservableCollection<OrderDetail> OrderDetails { get; } = new();

        public string OrderCode => CurrentOrder.OrderCode;
        public string TableName => CurrentOrder.TableName;
        public decimal SubTotal => CurrentOrder.SubTotal;
        public decimal DiscountAmount => CurrentOrder.DiscountAmount;
        public decimal TotalAmount => CurrentOrder.TotalAmount;

        public bool IsCashPayment
        {
            get => _isCashPayment;
            set
            {
                if (SetProperty(ref _isCashPayment, value))
                {
                    OnPropertyChanged(nameof(IsTransferPayment));
                    RecalculateChange();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool IsTransferPayment
        {
            get => !_isCashPayment;
            set => IsCashPayment = !value;
        }

        public string CustomerCashInput
        {
            get => _customerCashInput;
            set
            {
                if (SetProperty(ref _customerCashInput, value))
                {
                    RecalculateChange();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public decimal ChangeAmount
        {
            get => _changeAmount;
            private set => SetProperty(ref _changeAmount, value);
        }

        public bool IsCashInsufficient
        {
            get => _isCashInsufficient;
            private set => SetProperty(ref _isCashInsufficient, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public bool IsErrorMessage
        {
            get => _isErrorMessage;
            set => SetProperty(ref _isErrorMessage, value);
        }

        public bool IsPaymentCompleted
        {
            get => _isPaymentCompleted;
            private set => SetProperty(ref _isPaymentCompleted, value);
        }

        /// <summary>
        /// Sự kiện yêu cầu đóng hộp thoại PaymentDialog kèm kết quả (true = đã thanh toán thành công).
        /// </summary>
        public event Action<bool>? RequestClose;

        public ICommand ConfirmPaymentCommand { get; }
        public ICommand CancelCommand { get; }

        public PaymentViewModel()
            : this(new Order(), Array.Empty<OrderDetail>(), new OrderService(), null)
        {
        }

        public PaymentViewModel(
            Order currentOrder,
            IEnumerable<OrderDetail> orderDetails,
            OrderService? orderService = null,
            Action? onPaymentCompleted = null)
        {
            CurrentOrder = currentOrder ?? throw new ArgumentNullException(nameof(currentOrder));
            _orderService = orderService ?? new OrderService();
            _onPaymentCompleted = onPaymentCompleted;

            if (orderDetails != null)
            {
                foreach (OrderDetail detail in orderDetails)
                {
                    OrderDetails.Add(detail);
                }
            }

            _customerCashInput = CurrentOrder.TotalAmount.ToString("0", CultureInfo.InvariantCulture);
            RecalculateChange();

            ConfirmPaymentCommand = new RelayCommand(ExecuteConfirmPayment, CanExecuteConfirmPayment);
            CancelCommand = new RelayCommand(ExecuteCancel);
        }

        private bool CanExecuteConfirmPayment()
        {
            if (CurrentOrder.OrderId <= 0 || OrderDetails.Count == 0)
            {
                return false;
            }

            return !IsCashPayment || !IsCashInsufficient;
        }

        private void RecalculateChange()
        {
            if (!IsCashPayment)
            {
                ChangeAmount = 0m;
                IsCashInsufficient = false;
                ClearStatusMessage();
                return;
            }

            if (!TryParseMoney(CustomerCashInput, out decimal cashGiven))
            {
                ChangeAmount = 0m;
                IsCashInsufficient = true;
                SetStatusMessage("Vui lòng nhập số tiền khách đưa hợp lệ.", isError: true);
                return;
            }

            if (cashGiven < TotalAmount)
            {
                ChangeAmount = 0m;
                IsCashInsufficient = true;
                SetStatusMessage("Tiền khách đưa chưa đủ để thanh toán hóa đơn.", isError: true);
                return;
            }

            ChangeAmount = cashGiven - TotalAmount;
            IsCashInsufficient = false;
            ClearStatusMessage();
        }

        private void ExecuteConfirmPayment()
        {
            RecalculateChange();
            if (IsCashPayment && IsCashInsufficient)
            {
                return;
            }

            try
            {
                bool completed = _orderService.CompletePayment(CurrentOrder.OrderId, CurrentOrder.CoffeeTableId);
                if (!completed)
                {
                    SetStatusMessage("Không thể hoàn tất thanh toán. Vui lòng thử lại.", isError: true);
                    return;
                }

                IsPaymentCompleted = true;
                _onPaymentCompleted?.Invoke();
                RequestClose?.Invoke(true);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi chốt giao dịch thanh toán.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi thanh toán: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ExecuteCancel()
        {
            RequestClose?.Invoke(false);
        }

        private static bool TryParseMoney(string? raw, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(raw)) return false;

            string cleaned = raw.Trim()
                .Replace(".", string.Empty)
                .Replace(",", string.Empty)
                .Replace("đ", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace(" ", string.Empty);

            return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out value) && value >= 0;
        }

        private void SetStatusMessage(string message, bool isError)
        {
            IsErrorMessage = isError;
            StatusMessage = message;
        }

        private void ClearStatusMessage()
        {
            IsErrorMessage = false;
            StatusMessage = string.Empty;
        }
    }
}
