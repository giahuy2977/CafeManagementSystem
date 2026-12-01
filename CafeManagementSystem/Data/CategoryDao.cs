using System;
using System.Collections.Generic;
using CafeManagementSystem.Models;
using Microsoft.Data.SqlClient;

namespace CafeManagementSystem.Data
{
    /// <summary>
    /// DAO thao tác bảng Category (CRUD & xóa mềm IsDeleted = 1).
    /// </summary>
    public class CategoryDao
    {
        public List<Category> GetAllActive()
        {
            const string sql = @"
                SELECT CategoryId, CategoryName, Description, IsDeleted
                FROM Category
                WHERE IsDeleted = 0
                ORDER BY CategoryName ASC;";

            var categories = new List<Category>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                categories.Add(MapCategory(reader));
            }

            return categories;
        }

        public Category? GetById(int categoryId)
        {
            const string sql = @"
                SELECT CategoryId, CategoryName, Description, IsDeleted
                FROM Category
                WHERE CategoryId = @CategoryId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@CategoryId", categoryId);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapCategory(reader) : null;
        }

        public int Insert(Category category)
        {
            ArgumentNullException.ThrowIfNull(category);

            const string sql = @"
                INSERT INTO Category (CategoryName, Description, IsDeleted)
                OUTPUT INSERTED.CategoryId
                VALUES (@CategoryName, @Description, 0);";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@CategoryName", category.CategoryName.Trim());
            cmd.Parameters.AddWithValue("@Description", string.IsNullOrWhiteSpace(category.Description)
                ? DBNull.Value
                : category.Description.Trim());

            conn.Open();
            object? result = cmd.ExecuteScalar();
            if (result != null && result != DBNull.Value)
            {
                category.CategoryId = Convert.ToInt32(result);
                category.IsDeleted = false;
                return category.CategoryId;
            }

            return 0;
        }

        public bool Update(Category category)
        {
            ArgumentNullException.ThrowIfNull(category);

            const string sql = @"
                UPDATE Category
                SET CategoryName = @CategoryName,
                    Description = @Description
                WHERE CategoryId = @CategoryId AND IsDeleted = 0;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@CategoryId", category.CategoryId);
            cmd.Parameters.AddWithValue("@CategoryName", category.CategoryName.Trim());
            cmd.Parameters.AddWithValue("@Description", string.IsNullOrWhiteSpace(category.Description)
                ? DBNull.Value
                : category.Description.Trim());

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool SoftDelete(int categoryId)
        {
            const string sql = @"
                UPDATE Category
                SET IsDeleted = 1
                WHERE CategoryId = @CategoryId AND IsDeleted = 0;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@CategoryId", categoryId);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        private static Category MapCategory(SqlDataReader reader)
        {
            int descriptionOrdinal = reader.GetOrdinal("Description");

            return new Category
            {
                CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                Description = reader.IsDBNull(descriptionOrdinal) ? null : reader.GetString(descriptionOrdinal),
                IsDeleted = reader.GetBoolean(reader.GetOrdinal("IsDeleted"))
            };
        }
    }
}
