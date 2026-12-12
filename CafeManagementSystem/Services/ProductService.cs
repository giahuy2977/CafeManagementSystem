using System;
using System.Collections.Generic;
using System.Linq;
using CafeManagementSystem.Data;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Services
{
    /// <summary>
    /// Service xử lý nghiệp vụ Sản phẩm / Thực đơn: kiểm tra quyền Owner, validate giá bán &amp; giá vốn, xóa mềm.
    /// </summary>
    public class ProductService
    {
        private readonly ProductDao _productDao;

        public ProductService()
            : this(new ProductDao())
        {
        }

        public ProductService(ProductDao productDao)
        {
            _productDao = productDao;
        }

        public List<Product> GetAllActive()
        {
            return _productDao.GetAllActive();
        }

        public List<Product> GetAvailableProducts()
        {
            return _productDao.GetAvailableProducts();
        }

        public List<Product> GetByCategory(int categoryId)
        {
            if (categoryId <= 0) return GetAllActive();
            return _productDao.GetByCategory(categoryId);
        }

        public Product? GetById(int productId)
        {
            if (productId <= 0) return null;
            return _productDao.GetById(productId);
        }

        public List<Product> SearchProducts(string? keyword, int? categoryId = null, bool onlyAvailable = false)
        {
            IEnumerable<Product> query = onlyAvailable
                ? _productDao.GetAvailableProducts()
                : _productDao.GetAllActive();

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string trimmed = keyword.Trim();
                query = query.Where(p =>
                    p.ProductName.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                    p.CategoryName.Contains(trimmed, StringComparison.OrdinalIgnoreCase));
            }

            return query.ToList();
        }

        public int AddProduct(Product product)
        {
            EnsureOwnerPermission("thêm sản phẩm");
            ValidateProduct(product);

            product.ProductName = product.ProductName.Trim();
            int newId = _productDao.Insert(product);
            if (newId <= 0)
            {
                throw new InvalidOperationException("Không thể thêm sản phẩm mới. Vui lòng thử lại.");
            }

            return newId;
        }

        public bool UpdateProduct(Product product)
        {
            EnsureOwnerPermission("cập nhật sản phẩm");
            ValidateProduct(product);

            if (product.ProductId <= 0)
            {
                throw new InvalidOperationException("Không xác định được sản phẩm cần cập nhật.");
            }

            product.ProductName = product.ProductName.Trim();
            return _productDao.Update(product);
        }

        public bool SoftDeleteProduct(int productId)
        {
            EnsureOwnerPermission("xóa mềm sản phẩm");

            if (productId <= 0)
            {
                throw new InvalidOperationException("Mã sản phẩm không hợp lệ.");
            }

            return _productDao.SoftDelete(productId);
        }

        public bool UpdateAvailability(int productId, bool isAvailable)
        {
            EnsureOwnerPermission("cập nhật trạng thái mở bán");

            if (productId <= 0)
            {
                throw new InvalidOperationException("Mã sản phẩm không hợp lệ.");
            }

            return _productDao.UpdateAvailability(productId, isAvailable);
        }

        private static void EnsureOwnerPermission(string actionName)
        {
            if (!UserSession.IsOwner)
            {
                throw new UnauthorizedAccessException($"Chỉ Chủ quán mới có quyền {actionName}.");
            }
        }

        private static void ValidateProduct(Product? product)
        {
            if (product == null)
            {
                throw new InvalidOperationException("Dữ liệu sản phẩm không hợp lệ.");
            }

            if (string.IsNullOrWhiteSpace(product.ProductName))
            {
                throw new InvalidOperationException("Tên sản phẩm không được để trống.");
            }

            if (product.ProductName.Trim().Length > 150)
            {
                throw new InvalidOperationException("Tên sản phẩm không được vượt quá 150 ký tự.");
            }

            if (product.CategoryId <= 0)
            {
                throw new InvalidOperationException("Vui lòng chọn danh mục cho sản phẩm.");
            }

            if (product.Price < 0)
            {
                throw new InvalidOperationException("Giá bán phải lớn hơn hoặc bằng 0.");
            }

            if (product.CostPrice < 0)
            {
                throw new InvalidOperationException("Giá vốn phải lớn hơn hoặc bằng 0.");
            }
        }
    }
}
