using System;
using System.Globalization;

namespace CafeManagementSystem.Helpers
{
    /// <summary>
    /// Helper dùng chung chuyển đổi chuỗi tiền tệ VNĐ (hỗ trợ cả dấu chấm "28.000", dấu phẩy "28,000" và hậu tố "đ").
    /// </summary>
    public static class MoneyHelper
    {
        public static bool TryParseMoney(string? raw, out decimal value, bool allowEmptyAsZero = false)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return allowEmptyAsZero;
            }

            string cleaned = raw.Trim()
                .Replace("vnđ", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("vnd", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("đ", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace(".", string.Empty)
                .Replace(",", string.Empty)
                .Replace(" ", string.Empty);

            if (!decimal.TryParse(cleaned, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return false;
            }

            return value >= 0m;
        }
    }
}
