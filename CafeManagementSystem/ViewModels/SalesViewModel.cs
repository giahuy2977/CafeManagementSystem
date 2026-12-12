using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;
using CafeManagementSystem.Services;
using CafeManagementSystem.Views;
using Microsoft.Data.SqlClient;

namespace CafeManagementSystem.ViewModels
{
    /// <summary>
    /// ViewModel điều khiển màn hình Bán hàng tại quầy POS 3 cột (SalesView):
    /// Cột 1: TablePanel (Tables) | Cột 2: MenuPanel (FilteredProducts) | Cột 3: OrderPanel (CurrentOrder, CurrentOrderDetails).
    /// </summary>
    public class SalesViewModel : BaseViewModel
    {
        private readonly CoffeeTableService _coffeeTableService;
        private readonly CategoryService _categoryService;
        private readonly ProductService _productService;
        private readonly OrderService _orderService;
        private readonly List<Product> _allProducts = new();

        private CoffeeTable? _selectedTable;
        private Category? _selectedCategory;
        private string _searchKeyword = string.Empty;
        private Order? _currentOrder;
        private string _discountInput = "0";
        private string _statusMessage = string.Empty;
        private bool _isErrorMessage;

        public ObservableCollection<CoffeeTable> Tables { get; } = new();
        public ObservableCollection<Category> Categories { get; } = new();
        public ObservableCollection<Category> FilterCategories { get; } = new();
        public ObservableCollection<Product> FilteredProducts { get; } = new();
        public ObservableCollection<OrderDetail> CurrentOrderDetails { get; } = new();

        public bool HasNoOrderItems => CurrentOrderDetails.Count == 0;

        public string EmptyOrderPromptText => SelectedTable == null
            ? "Chọn một bàn ở Sơ Đồ Bàn bên trái để bắt đầu gọi món."
            : $"{SelectedTable.TableName} chưa có món nào.\nHãy chọn món ở Thực Đơn giữa để thêm vào đơn.";

        public CoffeeTable? SelectedTable
        {
            get => _selectedTable;
            set
            {
                if (SetProperty(ref _selectedTable, value))
                {
                    OnPropertyChanged(nameof(EmptyOrderPromptText));
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public Category? SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                {
                    ApplyProductFilter();
                }
            }
        }

        public string SearchKeyword
        {
            get => _searchKeyword;
            set
            {
                if (SetProperty(ref _searchKeyword, value))
                {
                    ApplyProductFilter();
                }
            }
        }

        public Order? CurrentOrder
        {
            get => _currentOrder;
            set
            {
                if (SetProperty(ref _currentOrder, value))
                {
                    DiscountInput = value != null
                        ? value.DiscountAmount.ToString("0", CultureInfo.InvariantCulture)
                        : "0";
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string DiscountInput
        {
            get => _discountInput;
            set => SetProperty(ref _discountInput, value);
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

        public ICommand RefreshTablesCommand { get; }
        public ICommand SelectTableCommand { get; }
        public ICommand AddProductCommand { get; }
        public ICommand IncreaseQtyCommand { get; }
        public ICommand DecreaseQtyCommand { get; }
        public ICommand RemoveItemCommand { get; }
        public ICommand ApplyDiscountCommand { get; }
        public ICommand CancelOrderCommand { get; }
        public ICommand OpenPaymentCommand { get; }

        public SalesViewModel()
            : this(new CoffeeTableService(), new CategoryService(), new ProductService(), new OrderService())
        {
        }

        public SalesViewModel(
            CoffeeTableService coffeeTableService,
            CategoryService categoryService,
            ProductService productService,
            OrderService orderService)
        {
            _coffeeTableService = coffeeTableService;
            _categoryService = categoryService;
            _productService = productService;
            _orderService = orderService;

            RefreshTablesCommand = new RelayCommand(RefreshCatalogAndTables);
            SelectTableCommand = new RelayCommand(param => ExecuteSelectTable(param as CoffeeTable));
            AddProductCommand = new RelayCommand(param => ExecuteAddProduct(param as Product));
            IncreaseQtyCommand = new RelayCommand(param => ExecuteChangeQuantity(param as OrderDetail, +1));
            DecreaseQtyCommand = new RelayCommand(param => ExecuteChangeQuantity(param as OrderDetail, -1));
            RemoveItemCommand = new RelayCommand(param => ExecuteRemoveItem(param as OrderDetail));
            ApplyDiscountCommand = new RelayCommand(ExecuteApplyDiscount, () => CurrentOrder != null);
            CancelOrderCommand = new RelayCommand(ExecuteCancelOrder, () => CurrentOrder != null && SelectedTable != null);
            OpenPaymentCommand = new RelayCommand(
                ExecuteOpenPayment,
                () => CurrentOrder != null && SelectedTable != null && CurrentOrderDetails.Count > 0);

            LoadData();
        }

        public void LoadData()
        {
            RefreshCatalogAndTables();
        }

        /// <summary>
        /// Tải lại danh sách bàn, danh mục và món ăn nhưng giữ nguyên bàn &amp; hóa đơn đang chọn
        /// để nhân viên không bị mất Order khi chuyển qua lại giữa các tab Sidebar.
        /// </summary>
        public void RefreshCatalogAndTables()
        {
            ClearStatusMessage();

            try
            {
                int? selectedTableId = SelectedTable?.CoffeeTableId;
                int? selectedCategoryId = SelectedCategory?.CategoryId;

                ReloadTables(selectedTableId);

                List<Category> activeCategories = _categoryService.GetAllActive();
                Categories.Clear();
                FilterCategories.Clear();

                var allOption = new Category { CategoryId = 0, CategoryName = "Tất cả danh mục" };
                FilterCategories.Add(allOption);

                foreach (Category cat in activeCategories)
                {
                    Categories.Add(cat);
                    FilterCategories.Add(cat);
                }

                _selectedCategory = selectedCategoryId.HasValue
                    ? FilterCategories.FirstOrDefault(c => c.CategoryId == selectedCategoryId.Value) ?? allOption
                    : allOption;
                OnPropertyChanged(nameof(SelectedCategory));

                _allProducts.Clear();
                _allProducts.AddRange(_productService.GetAllActive());
                ApplyProductFilter();

                if (SelectedTable != null)
                {
                    LoadPendingOrderForTable(SelectedTable);
                }
            }
            catch (SqlException)
            {
                SetStatusMessage("Không thể kết nối SQL Server để tải dữ liệu bán hàng. Vui lòng kiểm tra Database.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi tải dữ liệu bán hàng: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ReloadTables(int? preserveSelectedTableId = null)
        {
            List<CoffeeTable> tables = _coffeeTableService.GetAllActive();
            Tables.Clear();
            foreach (CoffeeTable table in tables)
            {
                Tables.Add(table);
            }

            if (preserveSelectedTableId.HasValue)
            {
                SelectedTable = Tables.FirstOrDefault(t => t.CoffeeTableId == preserveSelectedTableId.Value);
            }
        }

        private void ApplyProductFilter()
        {
            IEnumerable<Product> filtered = _allProducts;

            if (SelectedCategory != null && SelectedCategory.CategoryId > 0)
            {
                filtered = filtered.Where(p => p.CategoryId == SelectedCategory.CategoryId);
            }

            if (!string.IsNullOrWhiteSpace(SearchKeyword))
            {
                string keyword = SearchKeyword.Trim();
                filtered = filtered.Where(p =>
                    p.ProductName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    p.CategoryName.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }

            FilteredProducts.Clear();
            foreach (Product item in filtered)
            {
                FilteredProducts.Add(item);
            }
        }

        private void ExecuteSelectTable(CoffeeTable? table)
        {
            if (table == null) return;

            ClearStatusMessage();
            SelectedTable = table;

            try
            {
                LoadPendingOrderForTable(table);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi tải đơn hàng của bàn.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi tải đơn hàng: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void LoadPendingOrderForTable(CoffeeTable table)
        {
            Order? pendingOrder = _orderService.GetPendingOrderByTable(table.CoffeeTableId);
            CurrentOrder = pendingOrder;

            CurrentOrderDetails.Clear();
            if (pendingOrder != null)
            {
                List<OrderDetail> details = _orderService.GetOrderDetails(pendingOrder.OrderId);
                foreach (OrderDetail detail in details)
                {
                    CurrentOrderDetails.Add(detail);
                }
            }

            OnPropertyChanged(nameof(HasNoOrderItems));
            OnPropertyChanged(nameof(EmptyOrderPromptText));
            CommandManager.InvalidateRequerySuggested();
        }

        private void ExecuteAddProduct(Product? product)
        {
            if (product == null) return;

            if (SelectedTable == null)
            {
                SetStatusMessage("Vui lòng chọn một bàn ở cột Sơ Đồ Bàn trước khi gọi món.", isError: true);
                return;
            }

            try
            {
                int tableId = SelectedTable.CoffeeTableId;
                Order updatedOrder = _orderService.AddProductToTable(tableId, product, 1);

                ReloadTables(tableId);
                CurrentOrder = updatedOrder;
                ReloadCurrentOrderDetails(updatedOrder.OrderId);

                SetStatusMessage($"Đã thêm \"{product.ProductName}\" vào {SelectedTable?.TableName}.", isError: false);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi gọi món.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi gọi món: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ExecuteChangeQuantity(OrderDetail? detail, int delta)
        {
            if (detail == null || CurrentOrder == null) return;

            try
            {
                int newQty = detail.Quantity + delta;
                Order? updatedOrder = _orderService.UpdateItemQuantity(CurrentOrder.OrderId, detail.OrderDetailId, newQty);

                CurrentOrder = updatedOrder;
                if (updatedOrder != null)
                {
                    ReloadCurrentOrderDetails(updatedOrder.OrderId);
                }

                ClearStatusMessage();
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi cập nhật số lượng món.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi cập nhật số lượng: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ExecuteRemoveItem(OrderDetail? detail)
        {
            if (detail == null || CurrentOrder == null) return;

            try
            {
                Order? updatedOrder = _orderService.RemoveItem(CurrentOrder.OrderId, detail.OrderDetailId);
                CurrentOrder = updatedOrder;
                if (updatedOrder != null)
                {
                    ReloadCurrentOrderDetails(updatedOrder.OrderId);
                }

                SetStatusMessage($"Đã xóa \"{detail.ProductName}\" khỏi hóa đơn.", isError: false);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi xóa món khỏi đơn.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi xóa món: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ExecuteApplyDiscount()
        {
            if (CurrentOrder == null) return;

            try
            {
                if (!TryParseMoney(DiscountInput, out decimal discountAmount))
                {
                    SetStatusMessage("Số tiền giảm giá không hợp lệ. Vui lòng nhập số từ 0 đến Tạm tính.", isError: true);
                    return;
                }

                Order updatedOrder = _orderService.ApplyDiscount(CurrentOrder, discountAmount);
                CurrentOrder = updatedOrder;
                SetStatusMessage("Đã áp dụng giảm giá cho hóa đơn.", isError: false);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi áp dụng giảm giá.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi áp dụng giảm giá: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ExecuteCancelOrder()
        {
            if (CurrentOrder == null || SelectedTable == null) return;

            MessageBoxResult confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn hủy đơn #{CurrentOrder.OrderCode} của {SelectedTable.TableName}?\nBàn sẽ được chuyển về trạng thái Trống (Available).",
                "Xác nhận hủy đơn hàng",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                int tableId = SelectedTable.CoffeeTableId;
                string orderCode = CurrentOrder.OrderCode;

                _orderService.CancelOrder(CurrentOrder.OrderId, tableId);
                CurrentOrder = null;
                CurrentOrderDetails.Clear();
                OnPropertyChanged(nameof(HasNoOrderItems));
                OnPropertyChanged(nameof(EmptyOrderPromptText));
                ReloadTables(tableId);

                SetStatusMessage($"Đã hủy đơn #{orderCode} và trả {SelectedTable?.TableName} về trạng thái Available.", isError: false);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi hủy đơn hàng.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi hủy đơn hàng: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ExecuteOpenPayment()
        {
            if (CurrentOrder == null || SelectedTable == null) return;

            if (CurrentOrderDetails.Count == 0)
            {
                SetStatusMessage("Đơn hàng chưa có món nào để thanh toán.", isError: true);
                return;
            }

            try
            {
                int tableId = SelectedTable.CoffeeTableId;
                string orderCode = CurrentOrder.OrderCode;
                string tableName = SelectedTable.TableName;

                var paymentVm = new PaymentViewModel(
                    CurrentOrder,
                    CurrentOrderDetails,
                    _orderService,
                    onPaymentCompleted: () => ReloadAfterPayment(tableId, orderCode, tableName));

                var dialog = new PaymentDialog
                {
                    DataContext = paymentVm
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
            catch (Exception ex)
            {
                SetStatusMessage($"Không thể mở hộp thoại thanh toán: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        /// <summary>
        /// Được gọi sau khi PaymentViewModel chốt SqlTransaction thành công để làm mới sơ đồ bàn và xóa đơn hiện tại.
        /// </summary>
        public void ReloadAfterPayment(int tableId, string orderCode, string tableName)
        {
            CurrentOrder = null;
            CurrentOrderDetails.Clear();
            OnPropertyChanged(nameof(HasNoOrderItems));
            OnPropertyChanged(nameof(EmptyOrderPromptText));
            ReloadTables(tableId);
            SetStatusMessage($"Thanh toán thành công hóa đơn #{orderCode}. {tableName} đã trở về trạng thái Available.", isError: false);
            CommandManager.InvalidateRequerySuggested();
        }

        private void ReloadCurrentOrderDetails(int orderId)
        {
            List<OrderDetail> details = _orderService.GetOrderDetails(orderId);
            CurrentOrderDetails.Clear();
            foreach (OrderDetail detail in details)
            {
                CurrentOrderDetails.Add(detail);
            }

            OnPropertyChanged(nameof(HasNoOrderItems));
            OnPropertyChanged(nameof(EmptyOrderPromptText));
        }

        private static bool TryParseMoney(string? raw, out decimal value)
        {
            return MoneyHelper.TryParseMoney(raw, out value, allowEmptyAsZero: true);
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
