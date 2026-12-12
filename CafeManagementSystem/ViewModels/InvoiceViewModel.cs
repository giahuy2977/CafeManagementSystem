using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;
using CafeManagementSystem.Services;
using CafeManagementSystem.Views.Dialogs;

namespace CafeManagementSystem.ViewModels
{
    /// <summary>
    /// Mục chọn bàn cho ComboBox lọc trên InvoiceView.
    /// </summary>
    public class TableFilterOption
    {
        public int? TableId { get; init; }
        public string TableName { get; init; } = string.Empty;

        public override string ToString() => TableName;
    }

    /// <summary>
    /// Mục chọn trạng thái hóa đơn tiếng Việt cho ComboBox lọc trên InvoiceView.
    /// </summary>
    public class OrderStatusFilterOption
    {
        public string Value { get; init; } = "All";
        public string Label { get; init; } = string.Empty;

        public override string ToString() => Label;
    }

    /// <summary>
    /// ViewModel điều khiển màn hình Tra cứu hóa đơn (InvoiceView) — tuân thủ kiến trúc 5 tầng qua OrderService &amp; CoffeeTableService.
    /// </summary>
    public class InvoiceViewModel : BaseViewModel
    {
        private readonly OrderService _orderService;
        private readonly CoffeeTableService _coffeeTableService;

        private string _searchOrderId = string.Empty;
        private DateTime? _fromDate;
        private DateTime? _toDate;
        private TableFilterOption? _selectedTable;
        private OrderStatusFilterOption? _selectedStatus;
        private string _statusMessage = string.Empty;
        private bool _isErrorMessage;

        public ObservableCollection<TableFilterOption> TableFilters { get; } = new();
        public ObservableCollection<OrderStatusFilterOption> StatusFilters { get; } = new()
        {
            new OrderStatusFilterOption { Value = "All", Label = "Tất cả trạng thái" },
            new OrderStatusFilterOption { Value = Order.StatusCompleted, Label = "Đã thanh toán" },
            new OrderStatusFilterOption { Value = Order.StatusPending, Label = "Đang phục vụ" },
            new OrderStatusFilterOption { Value = Order.StatusCancelled, Label = "Đã hủy" }
        };

        public ObservableCollection<Order> Invoices { get; } = new();

        public bool HasNoInvoices => Invoices.Count == 0;

        public string SearchOrderId
        {
            get => _searchOrderId;
            set => SetProperty(ref _searchOrderId, value);
        }

        public DateTime? FromDate
        {
            get => _fromDate;
            set => SetProperty(ref _fromDate, value);
        }

        public DateTime? ToDate
        {
            get => _toDate;
            set => SetProperty(ref _toDate, value);
        }

        public TableFilterOption? SelectedTable
        {
            get => _selectedTable;
            set => SetProperty(ref _selectedTable, value);
        }

        public OrderStatusFilterOption? SelectedStatus
        {
            get => _selectedStatus;
            set => SetProperty(ref _selectedStatus, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                if (SetProperty(ref _statusMessage, value))
                {
                    OnPropertyChanged(nameof(HasStatusMessage));
                }
            }
        }

        public bool IsErrorMessage
        {
            get => _isErrorMessage;
            set => SetProperty(ref _isErrorMessage, value);
        }

        public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

        public ICommand SearchCommand { get; }
        public ICommand ResetCommand { get; }
        public ICommand ViewDetailCommand { get; }

        public InvoiceViewModel()
            : this(new OrderService(), new CoffeeTableService())
        {
        }

        public InvoiceViewModel(OrderService orderService, CoffeeTableService coffeeTableService)
        {
            _orderService = orderService;
            _coffeeTableService = coffeeTableService;

            _selectedStatus = StatusFilters[0];

            SearchCommand = new RelayCommand(ExecuteSearch);
            ResetCommand = new RelayCommand(ExecuteReset);
            ViewDetailCommand = new RelayCommand(ExecuteViewDetail);

            LoadData();
        }

        public void LoadData()
        {
            LoadTableFilters();
            ExecuteSearch();
        }

        private void LoadTableFilters()
        {
            int? previousTableId = SelectedTable?.TableId;

            TableFilters.Clear();
            var allOption = new TableFilterOption { TableId = null, TableName = "Tất cả bàn" };
            TableFilters.Add(allOption);

            try
            {
                foreach (CoffeeTable table in _coffeeTableService.GetAllActive())
                {
                    TableFilters.Add(new TableFilterOption
                    {
                        TableId = table.CoffeeTableId,
                        TableName = table.TableName
                    });
                }
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Không thể tải danh sách bàn: {ex.Message}", isError: true);
            }

            SelectedTable = TableFilters.FirstOrDefault(t => t.TableId == previousTableId) ?? allOption;
        }

        private void ExecuteSearch()
        {
            ClearStatusMessage();
            try
            {
                var results = _orderService.SearchOrders(
                    orderCode: SearchOrderId,
                    fromDate: FromDate,
                    toDate: ToDate,
                    tableId: SelectedTable?.TableId,
                    status: SelectedStatus?.Value);

                Invoices.Clear();
                foreach (Order order in results)
                {
                    Invoices.Add(order);
                }

                OnPropertyChanged(nameof(HasNoInvoices));
            }
            catch (ArgumentException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Không thể tra cứu hóa đơn: {ex.Message}", isError: true);
            }
        }

        private void ExecuteReset()
        {
            SearchOrderId = string.Empty;
            FromDate = null;
            ToDate = null;
            SelectedTable = TableFilters.Count > 0 ? TableFilters[0] : null;
            SelectedStatus = StatusFilters[0];
            ExecuteSearch();
        }

        private void ExecuteViewDetail(object? parameter)
        {
            if (parameter is not Order order)
            {
                return;
            }

            var dialog = new InvoiceDetailDialog
            {
                DataContext = new InvoiceDetailViewModel(order, _orderService)
            };

            Window? ownerWindow = Application.Current?.Windows
                .OfType<Window>()
                .FirstOrDefault(w => w.IsActive) ?? Application.Current?.MainWindow;

            if (ownerWindow != null && !ReferenceEquals(ownerWindow, dialog))
            {
                dialog.Owner = ownerWindow;
            }

            dialog.ShowDialog();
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
