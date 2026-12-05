using System;
using System.Collections.Generic;
using System.Linq;
using CafeManagementSystem.Data;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Services
{
    /// <summary>
    /// Service xử lý nghiệp vụ Danh mục thực đơn: kiểm tra quyền Owner và validate dữ liệu đầu vào.
    /// </summary>
    public class CategoryService
    {
        private readonly CategoryDao _categoryDao;

        public CategoryService()
            : this(new CategoryDao())
        {
        }

        public CategoryService(CategoryDao categoryDao)
        {
            _categoryDao = categoryDao;
        }

        public List<Category> GetAllActive()
        {
            return _categoryDao.GetAllActive();
        }

        public Category? GetById(int categoryId)
        {
            if (categoryId <= 0) return null;
            return _categoryDao.GetById(categoryId);
        }

        public int AddCategory(Category category)
        {
            EnsureOwnerPermission("thêm danh mục");
            ValidateCategory(category);

            string trimmedName = category.CategoryName.Trim();
            bool exists = _categoryDao.GetAllActive()
                .Any(c => string.Equals(c.CategoryName.Trim(), trimmedName, StringComparison.OrdinalIgnoreCase));
            if (exists)
            {
                throw new InvalidOperationException($"Danh mục \"{trimmedName}\" đã tồn tại.");
            }

            category.CategoryName = trimmedName;
            category.Description = string.IsNullOrWhiteSpace(category.Description)
                ? null
                : category.Description.Trim();

            int newId = _categoryDao.Insert(category);
            if (newId <= 0)
            {
                throw new InvalidOperationException("Không thể thêm danh mục mới. Vui lòng thử lại.");
            }

            return newId;
        }

        public bool UpdateCategory(Category category)
        {
            EnsureOwnerPermission("cập nhật danh mục");
            ValidateCategory(category);

            if (category.CategoryId <= 0)
            {
                throw new InvalidOperationException("Không xác định được danh mục cần cập nhật.");
            }

            string trimmedName = category.CategoryName.Trim();
            bool exists = _categoryDao.GetAllActive()
                .Any(c => c.CategoryId != category.CategoryId &&
                          string.Equals(c.CategoryName.Trim(), trimmedName, StringComparison.OrdinalIgnoreCase));
            if (exists)
            {
                throw new InvalidOperationException($"Danh mục \"{trimmedName}\" đã tồn tại.");
            }

            category.CategoryName = trimmedName;
            category.Description = string.IsNullOrWhiteSpace(category.Description)
                ? null
                : category.Description.Trim();

            return _categoryDao.Update(category);
        }

        public bool SoftDeleteCategory(int categoryId)
        {
            EnsureOwnerPermission("xóa mềm danh mục");

            if (categoryId <= 0)
            {
                throw new InvalidOperationException("Mã danh mục không hợp lệ.");
            }

            return _categoryDao.SoftDelete(categoryId);
        }

        private static void EnsureOwnerPermission(string actionName)
        {
            if (!UserSession.IsOwner)
            {
                throw new UnauthorizedAccessException($"Chỉ Chủ quán mới có quyền {actionName}.");
            }
        }

        private static void ValidateCategory(Category? category)
        {
            if (category == null)
            {
                throw new InvalidOperationException("Dữ liệu danh mục không hợp lệ.");
            }

            if (string.IsNullOrWhiteSpace(category.CategoryName))
            {
                throw new InvalidOperationException("Tên danh mục không được để trống.");
            }

            if (category.CategoryName.Trim().Length > 100)
            {
                throw new InvalidOperationException("Tên danh mục không được vượt quá 100 ký tự.");
            }
        }
    }
}
