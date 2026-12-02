using System;
using System.Collections.Generic;
using CafeManagementSystem.Models;
using Microsoft.Data.SqlClient;

namespace CafeManagementSystem.Data
{
    /// <summary>
    /// DAO thao tác bảng CoffeeTable (lấy danh sách bàn đang hoạt động và cập nhật trạng thái bàn trong Transaction).
    /// </summary>
    public class CoffeeTableDao
    {
        public List<CoffeeTable> GetAllActive()
        {
            const string sql = @"
                SELECT CoffeeTableId, TableName, Status, IsActive
                FROM CoffeeTable
                WHERE IsActive = 1
                ORDER BY CoffeeTableId ASC;";

            var tables = new List<CoffeeTable>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                tables.Add(MapCoffeeTable(reader));
            }

            return tables;
        }

        public CoffeeTable? GetById(int tableId)
        {
            const string sql = @"
                SELECT CoffeeTableId, TableName, Status, IsActive
                FROM CoffeeTable
                WHERE CoffeeTableId = @CoffeeTableId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@CoffeeTableId", tableId);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapCoffeeTable(reader) : null;
        }

        public bool UpdateStatus(int tableId, string status)
        {
            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            return UpdateStatus(tableId, status, conn, null);
        }

        public bool UpdateStatus(int tableId, string status, SqlConnection conn, SqlTransaction? trans)
        {
            ArgumentNullException.ThrowIfNull(conn);

            string normalizedStatus = NormalizeStatus(status);

            const string sql = @"
                UPDATE CoffeeTable
                SET Status = @Status
                WHERE CoffeeTableId = @CoffeeTableId AND IsActive = 1;";

            using var cmd = new SqlCommand(sql, conn, trans);
            cmd.Parameters.AddWithValue("@CoffeeTableId", tableId);
            cmd.Parameters.AddWithValue("@Status", normalizedStatus);

            return cmd.ExecuteNonQuery() > 0;
        }

        private static string NormalizeStatus(string status)
        {
            if (string.Equals(status?.Trim(), CoffeeTable.StatusAvailable, StringComparison.OrdinalIgnoreCase))
            {
                return CoffeeTable.StatusAvailable;
            }

            if (string.Equals(status?.Trim(), CoffeeTable.StatusOccupied, StringComparison.OrdinalIgnoreCase))
            {
                return CoffeeTable.StatusOccupied;
            }

            throw new ArgumentException("Trạng thái bàn chỉ chấp nhận 'Available' hoặc 'Occupied'.", nameof(status));
        }

        private static CoffeeTable MapCoffeeTable(SqlDataReader reader)
        {
            return new CoffeeTable
            {
                CoffeeTableId = reader.GetInt32(reader.GetOrdinal("CoffeeTableId")),
                TableName = reader.GetString(reader.GetOrdinal("TableName")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
            };
        }
    }
}
