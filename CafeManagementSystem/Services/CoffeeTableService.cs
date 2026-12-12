using System;
using System.Collections.Generic;
using System.Linq;
using CafeManagementSystem.Data;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Services
{
    /// <summary>
    /// Service xử lý nghiệp vụ Bàn cà phê (lấy danh sách bàn đang hoạt động và lọc theo trạng thái).
    /// </summary>
    public class CoffeeTableService
    {
        private readonly CoffeeTableDao _coffeeTableDao;

        public CoffeeTableService()
            : this(new CoffeeTableDao())
        {
        }

        public CoffeeTableService(CoffeeTableDao coffeeTableDao)
        {
            _coffeeTableDao = coffeeTableDao;
        }

        public List<CoffeeTable> GetAllActive()
        {
            return _coffeeTableDao.GetAllActive();
        }

        public CoffeeTable? GetById(int tableId)
        {
            if (tableId <= 0) return null;
            return _coffeeTableDao.GetById(tableId);
        }

        public List<CoffeeTable> GetByStatus(string? status)
        {
            List<CoffeeTable> tables = _coffeeTableDao.GetAllActive();

            if (string.IsNullOrWhiteSpace(status))
            {
                return tables;
            }

            string trimmed = status.Trim();
            if (string.Equals(trimmed, "All", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "Tất cả", StringComparison.OrdinalIgnoreCase))
            {
                return tables;
            }

            return tables
                .Where(t => string.Equals(t.Status?.Trim(), trimmed, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public List<CoffeeTable> GetAvailableTables() => GetByStatus(CoffeeTable.StatusAvailable);

        public List<CoffeeTable> GetOccupiedTables() => GetByStatus(CoffeeTable.StatusOccupied);
    }
}
