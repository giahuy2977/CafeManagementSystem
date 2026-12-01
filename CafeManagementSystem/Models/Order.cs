using System;

namespace CafeManagementSystem.Models
{
    /// <summary>
    /// Thực thể đơn hàng / hóa đơn bán hàng (bảng Orders).
    /// </summary>
    public class Order
    {
        public const string StatusPending = "Pending";
        public const string StatusCompleted = "Completed";
        public const string StatusCancelled = "Cancelled";

        public int OrderId { get; set; }
        public string OrderCode { get; set; } = string.Empty;
        public int CoffeeTableId { get; set; }
        public int AccountId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? PaidAt { get; set; }
        public string Status { get; set; } = StatusPending;
        public decimal SubTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }

        // Thuộc tính phụ trợ hiển thị trên SalesView và InvoiceView (lấy qua SQL JOIN CoffeeTable, Account)
        public string TableName { get; set; } = string.Empty;
        public string StaffName { get; set; } = string.Empty;

        // Tương thích Binding "{Binding Subtotal}" trên InvoiceView.xaml
        public decimal Subtotal
        {
            get => SubTotal;
            set => SubTotal = value;
        }

        public bool IsPending => string.Equals(Status?.Trim(), StatusPending, StringComparison.OrdinalIgnoreCase);
        public bool IsCompleted => string.Equals(Status?.Trim(), StatusCompleted, StringComparison.OrdinalIgnoreCase);
        public bool IsCancelled => string.Equals(Status?.Trim(), StatusCancelled, StringComparison.OrdinalIgnoreCase);
    }
}
