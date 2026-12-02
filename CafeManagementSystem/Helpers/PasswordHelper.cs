using System.Security.Cryptography;
using System.Text;

namespace CafeManagementSystem.Helpers
{
    /// <summary>
    /// Băm và đối chiếu mật khẩu. Dùng SHA-256, xuất chuỗi hex chữ thường (64 ký tự)
    /// để khớp với PasswordHash của dữ liệu mẫu trong CafeManagementDb.sql.
    /// </summary>
    public static class PasswordHelper
    {
        /// <summary>Băm mật khẩu dạng văn bản thành chuỗi SHA-256 hex chữ thường.</summary>
        public static string Hash(string plainPassword)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainPassword ?? string.Empty));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        /// <summary>So sánh mật khẩu người dùng nhập với mã băm lưu trong database.</summary>
        public static bool Verify(string plainPassword, string passwordHash)
        {
            if (string.IsNullOrEmpty(passwordHash)) return false;
            return string.Equals(Hash(plainPassword), passwordHash.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
