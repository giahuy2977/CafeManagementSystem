using System;
using System.Collections.Generic;
using CafeManagementSystem.Models;
using Microsoft.Data.SqlClient;

namespace CafeManagementSystem.Data
{
    /// <summary>
    /// DAO thao tác bảng Product (CRUD giá bán/giá vốn, đổi trạng thái phục vụ, xóa mềm IsDeleted = 1).
    /// </summary>
    public class ProductDao
    {
        private const string BaseProductSelectSql = @"
            SELECT p.ProductId, p.CategoryId,
                   ISNULL(c.CategoryName, N'') AS CategoryName,
                   p.ProductName, p.Price, p.CostPrice,
                   p.IsAvailable, p.IsDeleted
            FROM Product p
            LEFT JOIN Category c ON p.CategoryId = c.CategoryId";

        public List<Product> GetAllActive()
        {
            string sql = $@"
                {BaseProductSelectSql}
                WHERE p.IsDeleted = 0
                ORDER BY c.CategoryName ASC, p.ProductName ASC;";

            var products = new List<Product>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                products.Add(MapProduct(reader));
            }

            return products;
        }

        public List<Product> GetAvailableProducts()
        {
            string sql = $@"
                {BaseProductSelectSql}
                WHERE p.IsDeleted = 0 AND p.IsAvailable = 1
                ORDER BY c.CategoryName ASC, p.ProductName ASC;";

            var products = new List<Product>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                products.Add(MapProduct(reader));
            }

            return products;
        }

        public List<Product> GetByCategory(int categoryId)
        {
            string sql = $@"
                {BaseProductSelectSql}
                WHERE p.IsDeleted = 0 AND p.CategoryId = @CategoryId
                ORDER BY p.ProductName ASC;";

            var products = new List<Product>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@CategoryId", categoryId);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                products.Add(MapProduct(reader));
            }

            return products;
        }

        public Product? GetById(int productId)
        {
            string sql = $@"
                {BaseProductSelectSql}
                WHERE p.ProductId = @ProductId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@ProductId", productId);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapProduct(reader) : null;
        }

        public int Insert(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            const string sql = @"
                INSERT INTO Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted)
                OUTPUT INSERTED.ProductId
                VALUES (@CategoryId, @ProductName, @Price, @CostPrice, @IsAvailable, 0);";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@CategoryId", product.CategoryId);
            cmd.Parameters.AddWithValue("@ProductName", product.ProductName.Trim());
            cmd.Parameters.AddWithValue("@Price", product.Price);
            cmd.Parameters.AddWithValue("@CostPrice", product.CostPrice);
            cmd.Parameters.AddWithValue("@IsAvailable", product.IsAvailable);

            conn.Open();
            object? result = cmd.ExecuteScalar();
            if (result != null && result != DBNull.Value)
            {
                product.ProductId = Convert.ToInt32(result);
                product.IsDeleted = false;
                return product.ProductId;
            }

            return 0;
        }

        public bool Update(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            const string sql = @"
                UPDATE Product
                SET CategoryId = @CategoryId,
                    ProductName = @ProductName,
                    Price = @Price,
                    CostPrice = @CostPrice,
                    IsAvailable = @IsAvailable
                WHERE ProductId = @ProductId AND IsDeleted = 0;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@ProductId", product.ProductId);
            cmd.Parameters.AddWithValue("@CategoryId", product.CategoryId);
            cmd.Parameters.AddWithValue("@ProductName", product.ProductName.Trim());
            cmd.Parameters.AddWithValue("@Price", product.Price);
            cmd.Parameters.AddWithValue("@CostPrice", product.CostPrice);
            cmd.Parameters.AddWithValue("@IsAvailable", product.IsAvailable);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool SoftDelete(int productId)
        {
            const string sql = @"
                UPDATE Product
                SET IsDeleted = 1
                WHERE ProductId = @ProductId AND IsDeleted = 0;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@ProductId", productId);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool UpdateAvailability(int productId, bool isAvailable)
        {
            const string sql = @"
                UPDATE Product
                SET IsAvailable = @IsAvailable
                WHERE ProductId = @ProductId AND IsDeleted = 0;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@ProductId", productId);
            cmd.Parameters.AddWithValue("@IsAvailable", isAvailable);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        private static Product MapProduct(SqlDataReader reader)
        {
            int categoryNameOrdinal = reader.GetOrdinal("CategoryName");

            return new Product
            {
                ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
                CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                CategoryName = reader.IsDBNull(categoryNameOrdinal) ? string.Empty : reader.GetString(categoryNameOrdinal),
                ProductName = reader.GetString(reader.GetOrdinal("ProductName")),
                Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                CostPrice = reader.GetDecimal(reader.GetOrdinal("CostPrice")),
                IsAvailable = reader.GetBoolean(reader.GetOrdinal("IsAvailable")),
                IsDeleted = reader.GetBoolean(reader.GetOrdinal("IsDeleted"))
            };
        }
    }
}
