using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CafeManagementSystem.Data;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.ViewModels
{
    /// <summary>
    /// ViewModel điều khiển hộp thoại Chi tiết hóa đơn (InvoiceDetailDialog).
    /// </summary>
    public class InvoiceDetailViewModel : BaseViewModel
    {
        private readonly OrderDetailDao _orderDetailDao;

        private string _orderCode = string.Empty;
        private string _status = Order.StatusCompleted;
        private decimal _subTotal;
        private decimal _discountAmount;
        private decimal _totalAmount;

        public ObservableCollection<OrderDetail> OrderDetails { get; } = new();

        public string OrderCode
        {
            get => _orderCode;
            set => SetProperty(ref _orderCode, value);
        }

        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        public decimal SubTotal
        {
            get => _subTotal;
            set => SetProperty(ref _subTotal, value);
        }

        public decimal DiscountAmount
        {
            get => _discountAmount;
            set => SetProperty(ref _discountAmount, value);
        }

        public decimal TotalAmount
        {
            get => _totalAmount;
            set => SetProperty(ref _totalAmount, value);
        }

        public ICommand CloseDialogCommand { get; }

        public InvoiceDetailViewModel() : this(new OrderDetailDao())
        {
        }

        public InvoiceDetailViewModel(OrderDetailDao orderDetailDao)
        {
            _orderDetailDao = orderDetailDao;
            CloseDialogCommand = new RelayCommand(() => { });
        }

        public InvoiceDetailViewModel(Order order) : this()
        {
            LoadOrder(order);
        }

        public void LoadOrder(Order order)
        {
            ArgumentNullException.ThrowIfNull(order);

            OrderCode = order.OrderCode;
            Status = order.Status;
            SubTotal = order.SubTotal;
            DiscountAmount = order.DiscountAmount;
            TotalAmount = order.TotalAmount;

            try
            {
                var details = _orderDetailDao.GetOrderDetails(order.OrderId);
                OrderDetails.Clear();
                foreach (OrderDetail detail in details)
                {
                    OrderDetails.Add(detail);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tải chi tiết hóa đơn: {ex.Message}",
                    "Lỗi tải dữ liệu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
    }
}
