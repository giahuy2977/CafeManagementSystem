namespace CafeManagementSystem.Models
{
    /// <summary>
    /// Thực thể sản phẩm trong thực đơn (bảng Product).
    /// </summary>
    public class Product
    {
        public int ProductId { get; set; }
        public int CategoryId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal CostPrice { get; set; }
        public bool IsAvailable { get; set; } = true;
        public bool IsDeleted { get; set; }

        // Thuộc tính phụ trợ hiển thị tên danh mục trên MenuView/SalesView (lấy qua SQL JOIN Category)
        public string CategoryName { get; set; } = string.Empty;
    }
}
