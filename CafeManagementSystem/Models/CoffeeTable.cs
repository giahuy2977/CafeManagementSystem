using System;

namespace CafeManagementSystem.Models
{
    /// <summary>
    /// Thực thể bàn phục vụ tại quầy (bảng CoffeeTable).
    /// </summary>
    public class CoffeeTable
    {
        public const string StatusAvailable = "Available";
        public const string StatusOccupied = "Occupied";

        public int CoffeeTableId { get; set; }
        public string TableName { get; set; } = string.Empty;
        public string Status { get; set; } = StatusAvailable;
        public bool IsActive { get; set; } = true;

        public bool IsAvailable => string.Equals(Status?.Trim(), StatusAvailable, StringComparison.OrdinalIgnoreCase);
        public bool IsOccupied => string.Equals(Status?.Trim(), StatusOccupied, StringComparison.OrdinalIgnoreCase);
    }
}
