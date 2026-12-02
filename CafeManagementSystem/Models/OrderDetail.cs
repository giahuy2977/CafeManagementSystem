namespace CafeManagementSystem.Models
{
    /// <summary>
    /// Thực thể chi tiết từng món trong hóa đơn (bảng OrderDetail).
    /// Lưu cứng UnitPrice và UnitCost tại thời điểm gọi món để bảo toàn lịch sử doanh thu và lợi nhuận.
    /// </summary>
    public class OrderDetail
    {
        private int _quantity;
        private decimal _unitPrice;
        private decimal _lineTotal;

        public int OrderDetailId { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }

        // Thuộc tính phụ trợ hiển thị tên món (lấy qua SQL JOIN Product)
        public string ProductName { get; set; } = string.Empty;

        public int Quantity
        {
            get => _quantity;
            set
            {
                _quantity = value;
                _lineTotal = _quantity * _unitPrice;
            }
        }

        public decimal UnitPrice
        {
            get => _unitPrice;
            set
            {
                _unitPrice = value;
                _lineTotal = _quantity * _unitPrice;
            }
        }

        public decimal UnitCost { get; set; }

        public decimal LineTotal
        {
            get => _lineTotal;
            set => _lineTotal = value;
        }
    }
}
