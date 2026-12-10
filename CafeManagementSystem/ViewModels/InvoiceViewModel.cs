using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CafeManagementSystem.Data;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;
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
    /// ViewModel điều khiển màn hình Tra cứu hóa đơn (InvoiceView).
    /// </summary>
    public class InvoiceViewModel : BaseViewModel
    {
        private readonly OrderDao _orderDao;
        private readonly CoffeeTableDao _coffeeTableDao;

        private string _searchOrderId = string.Empty;
        private DateTime? _fromDate;
        private DateTime? _toDate;
        private TableFilterOption? _selectedTable;
        private string _selectedStatus = "All";

        public ObservableCollection<TableFilterOption> TableFilters { get; } = new();
        public ObservableCollection<string> StatusFilters { get; } = new()
        {
            "All",
            Order.StatusCompleted,
            Order.StatusPending,
            Order.StatusCancelled
        };

        public ObservableCollection<Order> Invoices { get; } = new();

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

        public string SelectedStatus
        {
            get => _selectedStatus;
            set => SetProperty(ref _selectedStatus, value);
        }

        public ICommand SearchCommand { get; }
        public ICommand ResetCommand { get; }
        public ICommand ViewDetailCommand { get; }

        public InvoiceViewModel() : this(new OrderDao(), new CoffeeTableDao())
        {
        }

        public InvoiceViewModel(OrderDao orderDao, CoffeeTableDao coffeeTableDao)
        {
            _orderDao = orderDao;
            _coffeeTableDao = coffeeTableDao;

            SearchCommand = new RelayCommand(ExecuteSearch);
            ResetCommand = new RelayCommand(ExecuteReset);
            ViewDetailCommand = new RelayCommand(ExecuteViewDetail);

            LoadTableFilters();
            ExecuteSearch();
        }

        private void LoadTableFilters()
        {
            TableFilters.Clear();
            var allOption = new TableFilterOption { TableId = null, TableName = "All Tables" };
            TableFilters.Add(allOption);

            try
            {
                foreach (CoffeeTable table in _coffeeTableDao.GetAllActive())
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
                MessageBox.Show(
                    $"Không thể tải danh sách bàn: {ex.Message}",
                    "Cảnh báo",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            SelectedTable = allOption;
        }

        private void ExecuteSearch()
        {
            try
            {
                if (FromDate.HasValue && ToDate.HasValue && FromDate.Value.Date > ToDate.Value.Date)
                {
                    MessageBox.Show(
                        "Ngày bắt đầu không được lớn hơn ngày kết thúc.",
                        "Bộ lọc không hợp lệ",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                var results = _orderDao.SearchOrders(
                    orderCode: SearchOrderId,
                    fromDate: FromDate,
                    toDate: ToDate,
                    tableId: SelectedTable?.TableId,
                    status: SelectedStatus);

                Invoices.Clear();
                foreach (Order order in results)
                {
                    Invoices.Add(order);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Không thể tra cứu hóa đơn: {ex.Message}",
                    "Lỗi tra cứu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void ExecuteReset()
        {
            SearchOrderId = string.Empty;
            FromDate = null;
            ToDate = null;
            SelectedTable = TableFilters.Count > 0 ? TableFilters[0] : null;
            SelectedStatus = "All";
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
                DataContext = new InvoiceDetailViewModel(order),
                Owner = Application.Current?.MainWindow
            };

            dialog.ShowDialog();
        }
    }
}
