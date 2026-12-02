namespace CafeManagementSystem.Models
{
    /// <summary>
    /// Thực thể danh mục sản phẩm (bảng Category).
    /// </summary>
    public class Category
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsDeleted { get; set; }
    }
}
