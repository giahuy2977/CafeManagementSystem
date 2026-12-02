using System;
using System.Collections.Generic;
using CafeManagementSystem.Models;
using Microsoft.Data.SqlClient;

namespace CafeManagementSystem.Data
{
    /// <summary>
    /// DAO thao tác bảng OrderDetail (đọc chi tiết hóa đơn kèm tên món, lưu cứng UnitPrice &amp; UnitCost).
    /// </summary>
    public class OrderDetailDao
    {
        private const string BaseOrderDetailSelectSql = @"
            SELECT od.OrderDetailId, od.OrderId, od.ProductId,
                   ISNULL(p.ProductName, N'') AS ProductName,
                   od.Quantity, od.UnitPrice, od.UnitCost, od.LineTotal
            FROM OrderDetail od
            LEFT JOIN Product p ON od.ProductId = p.ProductId";

        public List<OrderDetail> GetDetailsByOrderId(int orderId)
        {
            string sql = $@"
                {BaseOrderDetailSelectSql}
                WHERE od.OrderId = @OrderId
                ORDER BY od.OrderDetailId ASC;";

            var details = new List<OrderDetail>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@OrderId", orderId);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                details.Add(MapOrderDetail(reader));
            }

            return details;
        }

        /// <summary>
        /// Hàm đọc chi tiết hóa đơn cung cấp sẵn cho phân hệ Hóa đơn (InvoiceDetailView).
        /// </summary>
        public List<OrderDetail> GetOrderDetails(int orderId) => GetDetailsByOrderId(orderId);

        public OrderDetail? GetByOrderAndProduct(int orderId, int productId)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            return GetByOrderAndProduct(orderId, productId, conn, null);
        }

        public OrderDetail? GetByOrderAndProduct(int orderId, int productId, SqlConnection conn, SqlTransaction? trans)
        {
            ArgumentNullException.ThrowIfNull(conn);

            string sql = $@"
                {BaseOrderDetailSelectSql}
                WHERE od.OrderId = @OrderId AND od.ProductId = @ProductId;";

            using var cmd = new SqlCommand(sql, conn, trans);
            cmd.Parameters.AddWithValue("@OrderId", orderId);
            cmd.Parameters.AddWithValue("@ProductId", productId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapOrderDetail(reader) : null;
        }

        public int Insert(OrderDetail detail)
        {
            ArgumentNullException.ThrowIfNull(detail);

            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            return Insert(detail, conn, null);
        }

        public int Insert(OrderDetail detail, SqlConnection conn, SqlTransaction? trans)
        {
            ArgumentNullException.ThrowIfNull(detail);
            ArgumentNullException.ThrowIfNull(conn);

            if (detail.Quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(detail), "Số lượng món phải lớn hơn 0.");
            }

            decimal lineTotal = detail.Quantity * detail.UnitPrice;

            const string sql = @"
                INSERT INTO OrderDetail (OrderId, ProductId, Quantity, UnitPrice, UnitCost, LineTotal)
                OUTPUT INSERTED.OrderDetailId
                VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice, @UnitCost, @LineTotal);";

            using var cmd = new SqlCommand(sql, conn, trans);
            cmd.Parameters.AddWithValue("@OrderId", detail.OrderId);
            cmd.Parameters.AddWithValue("@ProductId", detail.ProductId);
            cmd.Parameters.AddWithValue("@Quantity", detail.Quantity);
            cmd.Parameters.AddWithValue("@UnitPrice", detail.UnitPrice);
            cmd.Parameters.AddWithValue("@UnitCost", detail.UnitCost);
            cmd.Parameters.AddWithValue("@LineTotal", lineTotal);

            object? result = cmd.ExecuteScalar();
            if (result != null && result != DBNull.Value)
            {
                detail.OrderDetailId = Convert.ToInt32(result);
                detail.LineTotal = lineTotal;
                return detail.OrderDetailId;
            }

            return 0;
        }

        public bool UpdateQuantity(int orderDetailId, int quantity)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            return UpdateQuantity(orderDetailId, quantity, conn, null);
        }

        public bool UpdateQuantity(int orderDetailId, int quantity, SqlConnection conn, SqlTransaction? trans)
        {
            ArgumentNullException.ThrowIfNull(conn);

            if (quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity), "Số lượng món phải lớn hơn 0.");
            }

            const string sql = @"
                UPDATE OrderDetail
                SET Quantity = @Quantity,
                    LineTotal = @Quantity * UnitPrice
                WHERE OrderDetailId = @OrderDetailId;";

            using var cmd = new SqlCommand(sql, conn, trans);
            cmd.Parameters.AddWithValue("@OrderDetailId", orderDetailId);
            cmd.Parameters.AddWithValue("@Quantity", quantity);

            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Delete(int orderDetailId)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            return Delete(orderDetailId, conn, null);
        }

        public bool Delete(int orderDetailId, SqlConnection conn, SqlTransaction? trans)
        {
            ArgumentNullException.ThrowIfNull(conn);

            const string sql = @"
                DELETE FROM OrderDetail
                WHERE OrderDetailId = @OrderDetailId;";

            using var cmd = new SqlCommand(sql, conn, trans);
            cmd.Parameters.AddWithValue("@OrderDetailId", orderDetailId);

            return cmd.ExecuteNonQuery() > 0;
        }

        public decimal CalculateSubTotal(int orderId)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            return CalculateSubTotal(orderId, conn, null);
        }

        public decimal CalculateSubTotal(int orderId, SqlConnection conn, SqlTransaction? trans)
        {
            ArgumentNullException.ThrowIfNull(conn);

            const string sql = @"
                SELECT ISNULL(SUM(LineTotal), 0)
                FROM OrderDetail
                WHERE OrderId = @OrderId;";

            using var cmd = new SqlCommand(sql, conn, trans);
            cmd.Parameters.AddWithValue("@OrderId", orderId);

            object? result = cmd.ExecuteScalar();
            return result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0m;
        }

        private static OrderDetail MapOrderDetail(SqlDataReader reader)
        {
            int productNameOrdinal = reader.GetOrdinal("ProductName");

            return new OrderDetail
            {
                OrderDetailId = reader.GetInt32(reader.GetOrdinal("OrderDetailId")),
                OrderId = reader.GetInt32(reader.GetOrdinal("OrderId")),
                ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
                ProductName = reader.IsDBNull(productNameOrdinal) ? string.Empty : reader.GetString(productNameOrdinal),
                Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
                UnitPrice = reader.GetDecimal(reader.GetOrdinal("UnitPrice")),
                UnitCost = reader.GetDecimal(reader.GetOrdinal("UnitCost")),
                LineTotal = reader.GetDecimal(reader.GetOrdinal("LineTotal"))
            };
        }
    }
}
