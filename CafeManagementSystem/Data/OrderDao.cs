using System;
using System.Collections.Generic;
using System.Text;
using CafeManagementSystem.Models;
using Microsoft.Data.SqlClient;

namespace CafeManagementSystem.Data
{
    /// <summary>
    /// DAO thao tác bảng Orders và các giao dịch bán hàng POS an toàn bằng SqlTransaction.
    /// Cung cấp hàm tra cứu hóa đơn (SearchOrders) dùng chung cho phân hệ Hóa đơn của Khánh.
    /// </summary>
    public class OrderDao
    {
        private const string BaseOrderSelectSql = @"
            SELECT o.OrderId, o.OrderCode, o.CoffeeTableId,
                   ISNULL(t.TableName, N'') AS TableName,
                   o.AccountId,
                   ISNULL(a.DisplayName, N'') AS StaffName,
                   o.CreatedAt, o.PaidAt, o.Status,
                   o.SubTotal, o.DiscountAmount, o.TotalAmount
            FROM Orders o
            LEFT JOIN CoffeeTable t ON o.CoffeeTableId = t.CoffeeTableId
            LEFT JOIN Account a ON o.AccountId = a.AccountId";

        private readonly OrderDetailDao _orderDetailDao = new();
        private readonly CoffeeTableDao _coffeeTableDao = new();

        public Order? GetPendingOrderByTable(int tableId)
        {
            const string sql = @"
                SELECT TOP 1
                       o.OrderId, o.OrderCode, o.CoffeeTableId,
                       ISNULL(t.TableName, N'') AS TableName,
                       o.AccountId,
                       ISNULL(a.DisplayName, N'') AS StaffName,
                       o.CreatedAt, o.PaidAt, o.Status,
                       o.SubTotal, o.DiscountAmount, o.TotalAmount
                FROM Orders o
                LEFT JOIN CoffeeTable t ON o.CoffeeTableId = t.CoffeeTableId
                LEFT JOIN Account a ON o.AccountId = a.AccountId
                WHERE o.CoffeeTableId = @CoffeeTableId AND o.Status = @Status
                ORDER BY o.CreatedAt DESC, o.OrderId DESC;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@CoffeeTableId", tableId);
            cmd.Parameters.AddWithValue("@Status", Order.StatusPending);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapOrder(reader) : null;
        }

        public Order? GetById(int orderId)
        {
            string sql = $@"
                {BaseOrderSelectSql}
                WHERE o.OrderId = @OrderId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@OrderId", orderId);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapOrder(reader) : null;
        }

        /// <summary>
        /// Lấy mã tài khoản nhân viên mặc định đang hoạt động (fallback khi chạy thử POS chưa qua LoginWindow).
        /// </summary>
        public int? GetDefaultStaffAccountId()
        {
            const string sql = @"
                SELECT TOP 1 AccountId
                FROM Account
                WHERE IsActive = 1
                ORDER BY CASE WHEN Username = N'staff' THEN 0 WHEN Role = N'Staff' THEN 1 ELSE 2 END, AccountId ASC;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            object? result = cmd.ExecuteScalar();
            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : null;
        }

        /// <summary>
        /// Tra cứu lịch sử hóa đơn có lọc động (JOIN CoffeeTable &amp; Account), dùng chung cho InvoiceView.
        /// </summary>
        public List<Order> SearchOrders(
            string? orderCode = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            int? tableId = null,
            string? status = null)
        {
            var sqlBuilder = new StringBuilder(BaseOrderSelectSql);
            sqlBuilder.Append(" WHERE 1 = 1");

            var orders = new List<Order>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand();
            cmd.Connection = conn;

            if (!string.IsNullOrWhiteSpace(orderCode))
            {
                sqlBuilder.Append(" AND o.OrderCode LIKE @OrderCode");
                cmd.Parameters.AddWithValue("@OrderCode", $"%{orderCode.Trim()}%");
            }

            if (fromDate.HasValue)
            {
                sqlBuilder.Append(" AND o.CreatedAt >= @FromDate");
                cmd.Parameters.AddWithValue("@FromDate", fromDate.Value.Date);
            }

            if (toDate.HasValue)
            {
                // Bao trọn đến cuối ngày toDate (< 00:00:00 ngày kế tiếp)
                sqlBuilder.Append(" AND o.CreatedAt < @ToDateExclusive");
                cmd.Parameters.AddWithValue("@ToDateExclusive", toDate.Value.Date.AddDays(1));
            }

            if (tableId.HasValue && tableId.Value > 0)
            {
                sqlBuilder.Append(" AND o.CoffeeTableId = @CoffeeTableId");
                cmd.Parameters.AddWithValue("@CoffeeTableId", tableId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                string trimmedStatus = status.Trim();
                if (!string.Equals(trimmedStatus, "All", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(trimmedStatus, "Tất cả", StringComparison.OrdinalIgnoreCase))
                {
                    sqlBuilder.Append(" AND o.Status = @Status");
                    cmd.Parameters.AddWithValue("@Status", trimmedStatus);
                }
            }

            sqlBuilder.Append(" ORDER BY o.CreatedAt DESC, o.OrderId DESC;");
            cmd.CommandText = sqlBuilder.ToString();

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                orders.Add(MapOrder(reader));
            }

            return orders;
        }

        /// <summary>
        /// Tạo mới đơn hàng ở trạng thái Pending (OUTPUT INSERTED.OrderId),
        /// chèn món đầu tiên (lưu cứng UnitPrice &amp; UnitCost) và đổi bàn sang Occupied trong cùng SqlTransaction.
        /// </summary>
        public int CreateOrderWithFirstItemTransaction(Order order, OrderDetail firstItem)
        {
            ArgumentNullException.ThrowIfNull(order);
            ArgumentNullException.ThrowIfNull(firstItem);

            if (order.CoffeeTableId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(order), "CoffeeTableId không hợp lệ.");
            }

            if (order.AccountId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(order), "AccountId không hợp lệ.");
            }

            if (firstItem.ProductId <= 0 || firstItem.Quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(firstItem), "Thông tin món đầu tiên không hợp lệ.");
            }

            if (string.IsNullOrWhiteSpace(order.OrderCode))
            {
                order.OrderCode = GenerateOrderCode();
            }

            decimal subTotal = firstItem.Quantity * firstItem.UnitPrice;
            decimal discountAmount = order.DiscountAmount >= 0 && order.DiscountAmount <= subTotal
                ? order.DiscountAmount
                : 0m;
            decimal totalAmount = subTotal - discountAmount;

            order.Status = Order.StatusPending;
            order.PaidAt = null;
            order.SubTotal = subTotal;
            order.DiscountAmount = discountAmount;
            order.TotalAmount = totalAmount;

            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();

            try
            {
                // Đảm bảo một bàn không mở trùng 2 đơn Pending cùng lúc
                const string checkPendingSql = @"
                    SELECT TOP 1 OrderId
                    FROM Orders WITH (UPDLOCK, HOLDLOCK)
                    WHERE CoffeeTableId = @CoffeeTableId AND Status = @PendingStatus;";

                using (var checkCmd = new SqlCommand(checkPendingSql, conn, trans))
                {
                    checkCmd.Parameters.AddWithValue("@CoffeeTableId", order.CoffeeTableId);
                    checkCmd.Parameters.AddWithValue("@PendingStatus", Order.StatusPending);
                    object? existingOrder = checkCmd.ExecuteScalar();
                    if (existingOrder != null && existingOrder != DBNull.Value)
                    {
                        throw new InvalidOperationException("Bàn này đang có đơn hàng chưa thanh toán.");
                    }
                }

                // 1. Chèn bảng Orders và lấy OrderId vừa sinh
                const string insertOrderSql = @"
                    INSERT INTO Orders (OrderCode, CoffeeTableId, AccountId, CreatedAt, PaidAt, Status, SubTotal, DiscountAmount, TotalAmount)
                    OUTPUT INSERTED.OrderId
                    VALUES (@OrderCode, @CoffeeTableId, @AccountId, SYSDATETIME(), NULL, @Status, @SubTotal, @DiscountAmount, @TotalAmount);";

                int newOrderId;
                using (var orderCmd = new SqlCommand(insertOrderSql, conn, trans))
                {
                    orderCmd.Parameters.AddWithValue("@OrderCode", order.OrderCode.Trim());
                    orderCmd.Parameters.AddWithValue("@CoffeeTableId", order.CoffeeTableId);
                    orderCmd.Parameters.AddWithValue("@AccountId", order.AccountId);
                    orderCmd.Parameters.AddWithValue("@Status", Order.StatusPending);
                    orderCmd.Parameters.AddWithValue("@SubTotal", subTotal);
                    orderCmd.Parameters.AddWithValue("@DiscountAmount", discountAmount);
                    orderCmd.Parameters.AddWithValue("@TotalAmount", totalAmount);

                    object? result = orderCmd.ExecuteScalar();
                    if (result == null || result == DBNull.Value)
                    {
                        throw new InvalidOperationException("Không thể tạo đơn hàng mới.");
                    }

                    newOrderId = Convert.ToInt32(result);
                }

                order.OrderId = newOrderId;
                order.CreatedAt = DateTime.Now;

                // 2. Chèn món đầu tiên vào OrderDetail (lưu cứng UnitPrice, UnitCost & LineTotal)
                firstItem.OrderId = newOrderId;
                int detailId = _orderDetailDao.Insert(firstItem, conn, trans);
                if (detailId <= 0)
                {
                    throw new InvalidOperationException("Không thể thêm chi tiết món đầu tiên vào đơn hàng.");
                }

                // 3. Cập nhật trạng thái bàn sang Occupied
                bool tableUpdated = _coffeeTableDao.UpdateStatus(
                    order.CoffeeTableId,
                    CoffeeTable.StatusOccupied,
                    conn,
                    trans);

                if (!tableUpdated)
                {
                    throw new InvalidOperationException("Không thể cập nhật trạng thái bàn sang Occupied.");
                }

                trans.Commit();
                return newOrderId;
            }
            catch
            {
                SafeRollback(trans);
                throw;
            }
        }

        /// <summary>
        /// Hoàn tất thanh toán hóa đơn (Status = Completed, PaidAt = SYSDATETIME())
        /// và trả trạng thái bàn về Available trong cùng SqlTransaction.
        /// </summary>
        public bool CompletePaymentTransaction(int orderId, int tableId)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();

            try
            {
                const string updateOrderSql = @"
                    UPDATE Orders
                    SET Status = @CompletedStatus,
                        PaidAt = SYSDATETIME()
                    WHERE OrderId = @OrderId
                      AND CoffeeTableId = @CoffeeTableId
                      AND Status = @PendingStatus;";

                using (var orderCmd = new SqlCommand(updateOrderSql, conn, trans))
                {
                    orderCmd.Parameters.AddWithValue("@OrderId", orderId);
                    orderCmd.Parameters.AddWithValue("@CoffeeTableId", tableId);
                    orderCmd.Parameters.AddWithValue("@CompletedStatus", Order.StatusCompleted);
                    orderCmd.Parameters.AddWithValue("@PendingStatus", Order.StatusPending);

                    if (orderCmd.ExecuteNonQuery() == 0)
                    {
                        SafeRollback(trans);
                        return false;
                    }
                }

                bool tableUpdated = _coffeeTableDao.UpdateStatus(
                    tableId,
                    CoffeeTable.StatusAvailable,
                    conn,
                    trans);

                if (!tableUpdated)
                {
                    SafeRollback(trans);
                    return false;
                }

                trans.Commit();
                return true;
            }
            catch
            {
                SafeRollback(trans);
                throw;
            }
        }

        /// <summary>
        /// Hủy đơn hàng đang phục vụ (Status = Cancelled)
        /// và trả trạng thái bàn về Available trong cùng SqlTransaction.
        /// </summary>
        public bool CancelOrderTransaction(int orderId, int tableId)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();

            try
            {
                const string cancelOrderSql = @"
                    UPDATE Orders
                    SET Status = @CancelledStatus
                    WHERE OrderId = @OrderId
                      AND CoffeeTableId = @CoffeeTableId
                      AND Status = @PendingStatus;";

                using (var orderCmd = new SqlCommand(cancelOrderSql, conn, trans))
                {
                    orderCmd.Parameters.AddWithValue("@OrderId", orderId);
                    orderCmd.Parameters.AddWithValue("@CoffeeTableId", tableId);
                    orderCmd.Parameters.AddWithValue("@CancelledStatus", Order.StatusCancelled);
                    orderCmd.Parameters.AddWithValue("@PendingStatus", Order.StatusPending);

                    if (orderCmd.ExecuteNonQuery() == 0)
                    {
                        SafeRollback(trans);
                        return false;
                    }
                }

                bool tableUpdated = _coffeeTableDao.UpdateStatus(
                    tableId,
                    CoffeeTable.StatusAvailable,
                    conn,
                    trans);

                if (!tableUpdated)
                {
                    SafeRollback(trans);
                    return false;
                }

                trans.Commit();
                return true;
            }
            catch
            {
                SafeRollback(trans);
                throw;
            }
        }

        /// <summary>
        /// Thêm mới hoặc cộng dồn số lượng món vào đơn Pending đang mở và tự tính lại SubTotal / TotalAmount trong cùng SqlTransaction.
        /// </summary>
        public bool AddOrIncrementItemTransaction(int orderId, OrderDetail item)
        {
            ArgumentNullException.ThrowIfNull(item);

            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();

            try
            {
                OrderDetail? existingDetail = _orderDetailDao.GetByOrderAndProduct(orderId, item.ProductId, conn, trans);
                if (existingDetail != null)
                {
                    int updatedQty = existingDetail.Quantity + item.Quantity;
                    if (!_orderDetailDao.UpdateQuantity(existingDetail.OrderDetailId, updatedQty, conn, trans))
                    {
                        SafeRollback(trans);
                        return false;
                    }
                }
                else
                {
                    item.OrderId = orderId;
                    if (_orderDetailDao.Insert(item, conn, trans) <= 0)
                    {
                        SafeRollback(trans);
                        return false;
                    }
                }

                bool totalsUpdated = RecalculateOrderTotals(orderId, conn, trans);
                if (!totalsUpdated)
                {
                    SafeRollback(trans);
                    return false;
                }

                trans.Commit();
                return true;
            }
            catch
            {
                SafeRollback(trans);
                throw;
            }
        }

        /// <summary>
        /// Cập nhật số lượng một dòng món và tự tính lại tổng tiền đơn Pending trong cùng SqlTransaction.
        /// </summary>
        public bool UpdateItemQuantityTransaction(int orderId, int orderDetailId, int newQuantity)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();

            try
            {
                if (!_orderDetailDao.UpdateQuantity(orderDetailId, newQuantity, conn, trans))
                {
                    SafeRollback(trans);
                    return false;
                }

                if (!RecalculateOrderTotals(orderId, conn, trans))
                {
                    SafeRollback(trans);
                    return false;
                }

                trans.Commit();
                return true;
            }
            catch
            {
                SafeRollback(trans);
                throw;
            }
        }

        /// <summary>
        /// Xóa một dòng món khỏi đơn Pending và tự tính lại tổng tiền trong cùng SqlTransaction.
        /// </summary>
        public bool RemoveItemTransaction(int orderId, int orderDetailId)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();

            try
            {
                if (!_orderDetailDao.Delete(orderDetailId, conn, trans))
                {
                    SafeRollback(trans);
                    return false;
                }

                if (!RecalculateOrderTotals(orderId, conn, trans))
                {
                    SafeRollback(trans);
                    return false;
                }

                trans.Commit();
                return true;
            }
            catch
            {
                SafeRollback(trans);
                throw;
            }
        }

        public bool UpdateTotals(int orderId, decimal subTotal, decimal discountAmount, decimal totalAmount)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            return UpdateTotals(orderId, subTotal, discountAmount, totalAmount, conn, null);
        }

        public bool UpdateTotals(
            int orderId,
            decimal subTotal,
            decimal discountAmount,
            decimal totalAmount,
            SqlConnection conn,
            SqlTransaction? trans)
        {
            ArgumentNullException.ThrowIfNull(conn);

            const string sql = @"
                UPDATE Orders
                SET SubTotal = @SubTotal,
                    DiscountAmount = @DiscountAmount,
                    TotalAmount = @TotalAmount
                WHERE OrderId = @OrderId AND Status = @PendingStatus;";

            using var cmd = new SqlCommand(sql, conn, trans);
            cmd.Parameters.AddWithValue("@OrderId", orderId);
            cmd.Parameters.AddWithValue("@SubTotal", subTotal);
            cmd.Parameters.AddWithValue("@DiscountAmount", discountAmount);
            cmd.Parameters.AddWithValue("@TotalAmount", totalAmount);
            cmd.Parameters.AddWithValue("@PendingStatus", Order.StatusPending);

            return cmd.ExecuteNonQuery() > 0;
        }

        public bool UpdateDiscount(int orderId, decimal discountAmount)
        {
            const string sql = @"
                UPDATE Orders
                SET DiscountAmount = @DiscountAmount,
                    TotalAmount = SubTotal - @DiscountAmount
                WHERE OrderId = @OrderId
                  AND Status = @PendingStatus
                  AND @DiscountAmount >= 0
                  AND @DiscountAmount <= SubTotal;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@OrderId", orderId);
            cmd.Parameters.AddWithValue("@DiscountAmount", discountAmount);
            cmd.Parameters.AddWithValue("@PendingStatus", Order.StatusPending);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool RecalculateOrderTotals(int orderId)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            return RecalculateOrderTotals(orderId, conn, null);
        }

        public bool RecalculateOrderTotals(int orderId, SqlConnection conn, SqlTransaction? trans)
        {
            ArgumentNullException.ThrowIfNull(conn);

            decimal subTotal = _orderDetailDao.CalculateSubTotal(orderId, conn, trans);

            // Tự giới hạn DiscountAmount <= SubTotal để luôn thỏa ràng buộc CK_Orders_Discount
            const string sql = @"
                UPDATE Orders
                SET SubTotal = @SubTotal,
                    DiscountAmount = CASE WHEN DiscountAmount > @SubTotal THEN @SubTotal ELSE DiscountAmount END,
                    TotalAmount = @SubTotal - CASE WHEN DiscountAmount > @SubTotal THEN @SubTotal ELSE DiscountAmount END
                WHERE OrderId = @OrderId AND Status = @PendingStatus;";

            using var cmd = new SqlCommand(sql, conn, trans);
            cmd.Parameters.AddWithValue("@OrderId", orderId);
            cmd.Parameters.AddWithValue("@SubTotal", subTotal);
            cmd.Parameters.AddWithValue("@PendingStatus", Order.StatusPending);

            return cmd.ExecuteNonQuery() > 0;
        }

        private static string GenerateOrderCode()
        {
            // Định dạng tối đa 23 ký tự, vừa cột OrderCode NVARCHAR(30) và tránh trùng lặp
            return $"ORD-{DateTime.Now:yyyyMMdd-HHmmss}-{Random.Shared.Next(100, 999)}";
        }

        private static void SafeRollback(SqlTransaction trans)
        {
            try
            {
                trans.Rollback();
            }
            catch
            {
                // Bỏ qua lỗi rollback nếu kết nối đã bị đóng
            }
        }

        private static Order MapOrder(SqlDataReader reader)
        {
            int tableNameOrdinal = reader.GetOrdinal("TableName");
            int staffNameOrdinal = reader.GetOrdinal("StaffName");
            int paidAtOrdinal = reader.GetOrdinal("PaidAt");

            return new Order
            {
                OrderId = reader.GetInt32(reader.GetOrdinal("OrderId")),
                OrderCode = reader.GetString(reader.GetOrdinal("OrderCode")),
                CoffeeTableId = reader.GetInt32(reader.GetOrdinal("CoffeeTableId")),
                TableName = reader.IsDBNull(tableNameOrdinal) ? string.Empty : reader.GetString(tableNameOrdinal),
                AccountId = reader.GetInt32(reader.GetOrdinal("AccountId")),
                StaffName = reader.IsDBNull(staffNameOrdinal) ? string.Empty : reader.GetString(staffNameOrdinal),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                PaidAt = reader.IsDBNull(paidAtOrdinal) ? null : reader.GetDateTime(paidAtOrdinal),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                SubTotal = reader.GetDecimal(reader.GetOrdinal("SubTotal")),
                DiscountAmount = reader.GetDecimal(reader.GetOrdinal("DiscountAmount")),
                TotalAmount = reader.GetDecimal(reader.GetOrdinal("TotalAmount"))
            };
        }
    }
}
