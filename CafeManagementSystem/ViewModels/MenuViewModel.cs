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
using Microsoft.Data.SqlClient;

namespace CafeManagementSystem.ViewModels
{
    /// <summary>
    /// ViewModel điều khiển màn hình Quản lý Thực đơn (MenuView).
    /// Tự động khóa Inline Panel khi là Staff (IsOwner = false) và hỗ trợ toàn quyền CRUD + xóa mềm cho Owner.
    /// </summary>
    public class MenuViewModel : BaseViewModel, IDisposable
    {
        private readonly CategoryService _categoryService;
        private readonly ProductService _productService;
        private readonly List<Product> _allProducts = new();
        private bool _disposed;

        private Product? _selectedProduct;
        private Category? _selectedCategoryFilter;
        private string _searchKeyword = string.Empty;

        // Các trường nhập liệu trên Inline Panel
        private string _productName = string.Empty;
        private int? _selectedCategoryId;
        private string _price = "0";
        private string _costPrice = "0";
        private bool _isAvailable = true;
        private string _newCategoryName = string.Empty;
        private string _statusMessage = string.Empty;
        private bool _isErrorMessage;

        public ObservableCollection<Category> Categories { get; } = new();
        public ObservableCollection<Category> FilterCategories { get; } = new();
        public ObservableCollection<Product> Products { get; } = new();

        public bool IsOwner => UserSession.IsOwner;
        public bool HasNoProducts => Products.Count == 0;

        public Product? SelectedProduct
        {
            get => _selectedProduct;
            set
            {
                if (SetProperty(ref _selectedProduct, value))
                {
                    PopulateFormFromSelection(value);
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public Category? SelectedCategoryFilter
        {
            get => _selectedCategoryFilter;
            set
            {
                if (SetProperty(ref _selectedCategoryFilter, value))
                {
                    ApplyFilter();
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
                    ApplyFilter();
                }
            }
        }

        public string ProductName
        {
            get => _productName;
            set => SetProperty(ref _productName, value);
        }

        public int? SelectedCategoryId
        {
            get => _selectedCategoryId;
            set => SetProperty(ref _selectedCategoryId, value);
        }

        public string Price
        {
            get => _price;
            set => SetProperty(ref _price, value);
        }

        public string CostPrice
        {
            get => _costPrice;
            set => SetProperty(ref _costPrice, value);
        }

        public bool IsAvailable
        {
            get => _isAvailable;
            set => SetProperty(ref _isAvailable, value);
        }

        public string NewCategoryName
        {
            get => _newCategoryName;
            set => SetProperty(ref _newCategoryName, value);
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

        public ICommand RefreshCommand { get; }
        public ICommand AddProductCommand { get; }
        public ICommand SaveProductCommand { get; }
        public ICommand DeleteProductCommand { get; }
        public ICommand ToggleAvailableCommand { get; }
        public ICommand AddCategoryCommand { get; }

        public MenuViewModel()
            : this(new CategoryService(), new ProductService())
        {
        }

        public MenuViewModel(CategoryService categoryService, ProductService productService)
        {
            _categoryService = categoryService;
            _productService = productService;

            RefreshCommand = new RelayCommand(LoadData);
            AddProductCommand = new RelayCommand(ExecuteAddProduct, () => IsOwner);
            SaveProductCommand = new RelayCommand(ExecuteSaveProduct, () => IsOwner);
            DeleteProductCommand = new RelayCommand(ExecuteDeleteProduct, () => IsOwner && SelectedProduct != null);
            ToggleAvailableCommand = new RelayCommand(ExecuteToggleAvailable, () => IsOwner && SelectedProduct != null);
            AddCategoryCommand = new RelayCommand(ExecuteAddCategory, () => IsOwner);

            UserSession.SessionChanged += OnSessionChanged;
            LoadData();
        }

        private void OnSessionChanged()
        {
            OnPropertyChanged(nameof(IsOwner));
            CommandManager.InvalidateRequerySuggested();
            LoadData();
        }

        public void LoadData()
        {
            OnPropertyChanged(nameof(IsOwner));
            ClearStatusMessage();

            try
            {
                int? previousFilterCatId = SelectedCategoryFilter?.CategoryId;
                int? previousFormCatId = _selectedCategoryId;
                int? previousProductId = SelectedProduct?.ProductId;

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

                _selectedCategoryFilter = previousFilterCatId.HasValue
                    ? FilterCategories.FirstOrDefault(c => c.CategoryId == previousFilterCatId.Value) ?? allOption
                    : allOption;
                OnPropertyChanged(nameof(SelectedCategoryFilter));

                int? restoredCatId = previousFormCatId.HasValue && Categories.Any(c => c.CategoryId == previousFormCatId.Value)
                    ? previousFormCatId.Value
                    : Categories.FirstOrDefault()?.CategoryId;
                _selectedCategoryId = restoredCatId;
                OnPropertyChanged(nameof(SelectedCategoryId));

                _allProducts.Clear();
                _allProducts.AddRange(_productService.GetAllActive());
                ApplyFilter();

                if (previousProductId.HasValue)
                {
                    SelectedProduct = Products.FirstOrDefault(p => p.ProductId == previousProductId.Value);
                }
            }
            catch (SqlException)
            {
                SetStatusMessage("Không thể kết nối SQL Server để tải dữ liệu thực đơn. Vui lòng kiểm tra Database.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi tải thực đơn: {ex.Message}", isError: true);
            }
        }

        private void ApplyFilter()
        {
            IEnumerable<Product> filtered = _allProducts;

            if (SelectedCategoryFilter != null && SelectedCategoryFilter.CategoryId > 0)
            {
                filtered = filtered.Where(p => p.CategoryId == SelectedCategoryFilter.CategoryId);
            }

            if (!string.IsNullOrWhiteSpace(SearchKeyword))
            {
                string keyword = SearchKeyword.Trim();
                filtered = filtered.Where(p =>
                    p.ProductName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    p.CategoryName.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }

            Products.Clear();
            foreach (Product item in filtered)
            {
                Products.Add(item);
            }

            OnPropertyChanged(nameof(HasNoProducts));
        }

        private void PopulateFormFromSelection(Product? product)
        {
            if (product == null)
            {
                ProductName = string.Empty;
                SelectedCategoryId = Categories.FirstOrDefault()?.CategoryId;
                Price = "0";
                CostPrice = "0";
                IsAvailable = true;
                return;
            }

            ProductName = product.ProductName;
            SelectedCategoryId = product.CategoryId;
            Price = product.Price.ToString("0", CultureInfo.InvariantCulture);
            CostPrice = product.CostPrice.ToString("0", CultureInfo.InvariantCulture);
            IsAvailable = product.IsAvailable;
        }

        private void ExecuteAddProduct()
        {
            // Nếu đang chọn một món sẵn có trong bảng: làm sạch form để chuyển sang chế độ thêm mới
            if (SelectedProduct != null)
            {
                SelectedProduct = null;
                SetStatusMessage("Đã làm sạch form. Nhập thông tin món mới rồi bấm Lưu món hoặc Thêm mới.", isError: false);
                return;
            }

            // Nếu đang ở chế độ thêm mới và đã nhập tên món: thực hiện thêm ngay vào SQL Server
            if (string.IsNullOrWhiteSpace(ProductName))
            {
                SetStatusMessage("Vui lòng nhập tên sản phẩm, giá bán và giá vốn trước khi thêm mới.", isError: true);
                return;
            }

            InsertNewProduct();
        }

        private void ExecuteSaveProduct()
        {
            if (SelectedProduct == null)
            {
                InsertNewProduct();
                return;
            }

            try
            {
                if (!TryParseMoney(Price, out decimal parsedPrice))
                {
                    SetStatusMessage("Giá bán không hợp lệ. Vui lòng nhập số nguyên dương (VNĐ).", isError: true);
                    return;
                }

                if (!TryParseMoney(CostPrice, out decimal parsedCostPrice))
                {
                    SetStatusMessage("Giá vốn không hợp lệ. Vui lòng nhập số nguyên dương (VNĐ).", isError: true);
                    return;
                }

                var updated = new Product
                {
                    ProductId = SelectedProduct.ProductId,
                    CategoryId = SelectedCategoryId ?? 0,
                    ProductName = ProductName,
                    Price = parsedPrice,
                    CostPrice = parsedCostPrice,
                    IsAvailable = IsAvailable
                };

                bool ok = _productService.UpdateProduct(updated);
                if (!ok)
                {
                    SetStatusMessage("Không thể lưu thay đổi sản phẩm. Vui lòng thử lại.", isError: true);
                    return;
                }

                int savedId = updated.ProductId;
                LoadData();
                SelectedProduct = Products.FirstOrDefault(p => p.ProductId == savedId);
                SetStatusMessage($"Đã cập nhật món \"{updated.ProductName.Trim()}\" thành công.", isError: false);
            }
            catch (UnauthorizedAccessException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi cập nhật sản phẩm.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi cập nhật sản phẩm: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void InsertNewProduct()
        {
            try
            {
                if (!TryParseMoney(Price, out decimal parsedPrice))
                {
                    SetStatusMessage("Giá bán không hợp lệ. Vui lòng nhập số nguyên dương (VNĐ).", isError: true);
                    return;
                }

                if (!TryParseMoney(CostPrice, out decimal parsedCostPrice))
                {
                    SetStatusMessage("Giá vốn không hợp lệ. Vui lòng nhập số nguyên dương (VNĐ).", isError: true);
                    return;
                }

                var product = new Product
                {
                    CategoryId = SelectedCategoryId ?? 0,
                    ProductName = ProductName,
                    Price = parsedPrice,
                    CostPrice = parsedCostPrice,
                    IsAvailable = IsAvailable
                };

                int newId = _productService.AddProduct(product);
                LoadData();
                SelectedProduct = Products.FirstOrDefault(p => p.ProductId == newId);
                SetStatusMessage($"Đã thêm món \"{product.ProductName.Trim()}\" thành công.", isError: false);
            }
            catch (UnauthorizedAccessException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi thêm sản phẩm mới.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi thêm sản phẩm: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ExecuteToggleAvailable()
        {
            if (SelectedProduct == null) return;

            try
            {
                int targetId = SelectedProduct.ProductId;
                string targetName = SelectedProduct.ProductName;
                bool newStatus = !SelectedProduct.IsAvailable;

                bool ok = _productService.UpdateAvailability(targetId, newStatus);
                if (!ok)
                {
                    SetStatusMessage("Không thể đổi trạng thái mở bán của món.", isError: true);
                    return;
                }

                LoadData();
                SelectedProduct = Products.FirstOrDefault(p => p.ProductId == targetId);
                string statusText = newStatus ? "Đang bán (Available)" : "Tạm hết (Out of Stock)";
                SetStatusMessage($"Đã chuyển \"{targetName}\" sang trạng thái {statusText}.", isError: false);
            }
            catch (UnauthorizedAccessException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi cập nhật trạng thái món.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi cập nhật trạng thái: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ExecuteDeleteProduct()
        {
            if (SelectedProduct == null) return;

            MessageBoxResult confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa mềm món \"{SelectedProduct.ProductName}\"?\n(Món sẽ bị ẩn khỏi thực đơn nhưng các hóa đơn cũ vẫn được bảo toàn nguyên vẹn.)",
                "Xác nhận xóa mềm món",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                string deletedName = SelectedProduct.ProductName;
                bool ok = _productService.SoftDeleteProduct(SelectedProduct.ProductId);
                if (!ok)
                {
                    SetStatusMessage("Không thể xóa mềm món. Vui lòng thử lại.", isError: true);
                    return;
                }

                SelectedProduct = null;
                LoadData();
                SetStatusMessage($"Đã xóa mềm món \"{deletedName}\" thành công.", isError: false);
            }
            catch (UnauthorizedAccessException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi xóa mềm món.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi xóa mềm món: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ExecuteAddCategory()
        {
            try
            {
                var category = new Category
                {
                    CategoryName = NewCategoryName
                };

                int newCategoryId = _categoryService.AddCategory(category);
                NewCategoryName = string.Empty;
                LoadData();
                SelectedCategoryId = newCategoryId;
                SetStatusMessage($"Đã thêm danh mục \"{category.CategoryName}\" thành công.", isError: false);
            }
            catch (UnauthorizedAccessException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (InvalidOperationException ex)
            {
                SetStatusMessage(ex.Message, isError: true);
            }
            catch (SqlException)
            {
                SetStatusMessage("Lỗi kết nối SQL Server khi thêm danh mục mới.", isError: true);
            }
            catch (Exception ex)
            {
                SetStatusMessage($"Lỗi thêm danh mục: {ex.Message}", isError: true);
            }
            finally
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private static bool TryParseMoney(string? raw, out decimal value)
        {
            return MoneyHelper.TryParseMoney(raw, out value, allowEmptyAsZero: false);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            UserSession.SessionChanged -= OnSessionChanged;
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
