using System;
using System.Collections.Generic;
using System.Linq;
using CafeManagementSystem.Data;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Services
{
    /// <summary>
    /// Service xử lý nghiệp vụ Bán hàng POS &amp; Hóa đơn: gọi món lưu tức thời, tăng/giảm/xóa món,
    /// áp dụng giảm giá (0 &lt;= DiscountAmount &lt;= SubTotal), hủy đơn, thanh toán SqlTransaction,
    /// và cung cấp SearchOrders / GetOrderDetails dùng chung cho phân hệ Hóa đơn của Khánh.
    /// </summary>
    public class OrderService
    {
        private readonly OrderDao _orderDao;
        private readonly OrderDetailDao _orderDetailDao;
        private readonly CoffeeTableDao _coffeeTableDao;

        public OrderService()
            : this(new OrderDao(), new OrderDetailDao(), new CoffeeTableDao())
        {
        }

        public OrderService(
            OrderDao orderDao,
            OrderDetailDao orderDetailDao,
            CoffeeTableDao coffeeTableDao)
        {
            _orderDao = orderDao;
            _orderDetailDao = orderDetailDao;
            _coffeeTableDao = coffeeTableDao;
        }

        public int ResolveCurrentAccountId()
        {
            if (UserSession.CurrentAccount != null && UserSession.CurrentAccount.AccountId > 0)
            {
                return UserSession.CurrentAccount.AccountId;
            }

            // Fallback khi chạy thử trực tiếp StaffMainWindow trước khi ghép LoginWindow
            return _orderDao.GetDefaultStaffAccountId() ?? 0;
        }

        public Order? GetPendingOrderByTable(int tableId)
        {
            if (tableId <= 0) return null;
            return _orderDao.GetPendingOrderByTable(tableId);
        }

        public Order? GetOrderById(int orderId)
        {
            if (orderId <= 0) return null;
            return _orderDao.GetById(orderId);
        }

        /// <summary>
        /// Hàm đọc chi tiết hóa đơn dùng chung cho SalesView và InvoiceDetailViewModel (Khánh).
        /// </summary>
        public List<OrderDetail> GetOrderDetails(int orderId)
        {
            if (orderId <= 0) return new List<OrderDetail>();
            return _orderDetailDao.GetDetailsByOrderId(orderId);
        }

        /// <summary>
        /// Hàm tra cứu lịch sử hóa đơn dùng chung cho InvoiceViewModel (Khánh).
        /// </summary>
        public List<Order> SearchOrders(
            string? orderCode = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            int? tableId = null,
            string? status = null)
        {
            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            {
                throw new ArgumentException("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            }

            return _orderDao.SearchOrders(orderCode, fromDate, toDate, tableId, status);
        }

        /// <summary>
        /// Gọi món vào bàn (lưu tức thời xuống SQL Server):
        /// - Nếu bàn chưa có đơn Pending: tạo đơn mới + chèn món đầu tiên + đổi bàn sang Occupied bằng SqlTransaction.
        /// - Nếu bàn đã có đơn Pending: tăng số lượng nếu món đã tồn tại, ngược lại chèn mới, rồi tự tính lại SubTotal &amp; TotalAmount.
        /// </summary>
        public Order AddProductToTable(int tableId, Product product, int quantity = 1)
        {
            if (tableId <= 0)
            {
                throw new InvalidOperationException("Vui lòng chọn bàn trước khi gọi món.");
            }

            if (product == null || product.ProductId <= 0)
            {
                throw new InvalidOperationException("Sản phẩm không hợp lệ.");
            }

            if (quantity <= 0)
            {
                throw new InvalidOperationException("Số lượng gọi món phải lớn hơn 0.");
            }

            if (product.IsDeleted || !product.IsAvailable)
            {
                throw new InvalidOperationException($"Món \"{product.ProductName}\" hiện đang tạm hết, không thể gọi.");
            }

            CoffeeTable? table = _coffeeTableDao.GetById(tableId);
            if (table == null || !table.IsActive)
            {
                throw new InvalidOperationException("Bàn không tồn tại hoặc đang ngừng hoạt động.");
            }

            Order? pendingOrder = _orderDao.GetPendingOrderByTable(tableId);
            if (pendingOrder == null)
            {
                int accountId = ResolveCurrentAccountId();
                if (accountId <= 0)
                {
                    throw new InvalidOperationException("Không xác định được tài khoản nhân viên đang phục vụ.");
                }

                var newOrder = new Order
                {
                    CoffeeTableId = tableId,
                    AccountId = accountId,
                    Status = Order.StatusPending,
                    DiscountAmount = 0m
                };

                var firstItem = new OrderDetail
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    Quantity = quantity,
                    UnitPrice = product.Price,
                    UnitCost = product.CostPrice
                };

                int newOrderId = _orderDao.CreateOrderWithFirstItemTransaction(newOrder, firstItem);
                return _orderDao.GetById(newOrderId) ?? newOrder;
            }

            // Bàn đã có đơn Pending: thêm/cộng dồn món và tính lại tổng tiền trong cùng SqlTransaction ở tầng DAO
            var itemToAdd = new OrderDetail
            {
                OrderId = pendingOrder.OrderId,
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                Quantity = quantity,
                UnitPrice = product.Price,
                UnitCost = product.CostPrice
            };

            if (!_orderDao.AddOrIncrementItemTransaction(pendingOrder.OrderId, itemToAdd))
            {
                throw new InvalidOperationException("Không thể thêm món vào đơn hàng đang phục vụ.");
            }

            return _orderDao.GetById(pendingOrder.OrderId) ?? pendingOrder;
        }

        /// <summary>
        /// Cập nhật số lượng món trong đơn Pending. Nếu số lượng mới &lt;= 0 sẽ tự động xóa món khỏi đơn.
        /// </summary>
        public Order? UpdateItemQuantity(int orderId, int orderDetailId, int newQuantity)
        {
            if (orderId <= 0 || orderDetailId <= 0)
            {
                throw new InvalidOperationException("Thông tin chi tiết đơn hàng không hợp lệ.");
            }

            if (newQuantity <= 0)
            {
                return RemoveItem(orderId, orderDetailId);
            }

            EnsurePendingOrder(orderId);

            if (!_orderDao.UpdateItemQuantityTransaction(orderId, orderDetailId, newQuantity))
            {
                throw new InvalidOperationException("Không tìm thấy món cần cập nhật số lượng.");
            }

            return _orderDao.GetById(orderId);
        }

        /// <summary>
        /// Xóa một món khỏi đơn Pending và tự động tính lại SubTotal / DiscountAmount / TotalAmount.
        /// </summary>
        public Order? RemoveItem(int orderId, int orderDetailId)
        {
            if (orderId <= 0 || orderDetailId <= 0)
            {
                throw new InvalidOperationException("Thông tin món cần xóa không hợp lệ.");
            }

            EnsurePendingOrder(orderId);

            if (!_orderDao.RemoveItemTransaction(orderId, orderDetailId))
            {
                throw new InvalidOperationException("Không tìm thấy món cần xóa trong đơn hàng.");
            }

            return _orderDao.GetById(orderId);
        }

        /// <summary>
        /// Áp dụng số tiền giảm giá (VNĐ) theo quy ước D5: 0 &lt;= discountAmount &lt;= SubTotal.
        /// </summary>
        public Order ApplyDiscount(Order order, decimal discountAmount)
        {
            if (order == null || order.OrderId <= 0)
            {
                throw new InvalidOperationException("Không có đơn hàng đang mở để áp dụng giảm giá.");
            }

            Order current = EnsurePendingOrder(order.OrderId);

            if (discountAmount < 0)
            {
                throw new InvalidOperationException("Số tiền giảm giá không được nhỏ hơn 0.");
            }

            if (discountAmount > current.SubTotal)
            {
                throw new InvalidOperationException("Số tiền giảm giá không được lớn hơn tạm tính của đơn hàng.");
            }

            if (!_orderDao.UpdateDiscount(current.OrderId, discountAmount))
            {
                throw new InvalidOperationException("Không thể cập nhật giảm giá. Vui lòng thử lại.");
            }

            Order updated = _orderDao.GetById(current.OrderId) ?? current;
            order.SubTotal = updated.SubTotal;
            order.DiscountAmount = updated.DiscountAmount;
            order.TotalAmount = updated.TotalAmount;
            return updated;
        }

        /// <summary>
        /// Hủy đơn hàng đang phục vụ (Status = Cancelled) và trả bàn về Available trong cùng SqlTransaction.
        /// </summary>
        public bool CancelOrder(int orderId, int tableId)
        {
            if (orderId <= 0 || tableId <= 0)
            {
                throw new InvalidOperationException("Thông tin đơn hàng hoặc bàn không hợp lệ.");
            }

            EnsurePendingOrder(orderId);

            bool cancelled = _orderDao.CancelOrderTransaction(orderId, tableId);
            if (!cancelled)
            {
                throw new InvalidOperationException("Không thể hủy đơn hàng. Đơn có thể đã được thanh toán hoặc đã hủy trước đó.");
            }

            return true;
        }

        /// <summary>
        /// Chốt thanh toán đơn hàng (Status = Completed, PaidAt = SYSDATETIME())
        /// và trả bàn về Available trong cùng SqlTransaction.
        /// </summary>
        public bool CompletePayment(int orderId, int tableId)
        {
            if (orderId <= 0 || tableId <= 0)
            {
                throw new InvalidOperationException("Thông tin đơn hàng hoặc bàn không hợp lệ.");
            }

            EnsurePendingOrder(orderId);

            List<OrderDetail> details = _orderDetailDao.GetDetailsByOrderId(orderId);
            if (details.Count == 0)
            {
                throw new InvalidOperationException("Đơn hàng chưa có món nào. Vui lòng gọi món hoặc hủy đơn.");
            }

            bool completed = _orderDao.CompletePaymentTransaction(orderId, tableId);
            if (!completed)
            {
                throw new InvalidOperationException("Không thể hoàn tất thanh toán. Vui lòng kiểm tra lại trạng thái đơn hàng.");
            }

            return true;
        }

        private Order EnsurePendingOrder(int orderId)
        {
            Order? current = _orderDao.GetById(orderId);
            if (current == null)
            {
                throw new InvalidOperationException("Đơn hàng không tồn tại.");
            }

            if (!current.IsPending)
            {
                throw new InvalidOperationException("Chỉ có thể thao tác trên đơn hàng đang phục vụ (Pending).");
            }

            return current;
        }
    }
}
