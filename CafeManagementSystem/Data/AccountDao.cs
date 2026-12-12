using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Data
{
    /// <summary>
    /// Lớp DAO thao tác với bảng dbo.Account: xác thực, đăng ký, quên/đổi mật khẩu
    /// và các hàm CRUD nhân sự cho StaffManagementView.
    /// Chỉ chứa câu lệnh SQL, KHÔNG chứa luật nghiệp vụ (việc đó thuộc về Service).
    /// </summary>
    public class AccountDao
    {
        private const string SelectColumns =
            "AccountId, Username, Email, PasswordHash, DisplayName, Phone, HourlyRate, Role, IsActive, CreatedAt";

        // Mã lỗi SQL Server khi vi phạm ràng buộc UNIQUE (Username hoặc Email bị trùng)
        private const int SqlUniqueConstraintViolation = 2627;
        private const int SqlUniqueIndexViolation = 2601;

        // ======================== XÁC THỰC / TRA CỨU ========================

        /// <summary>Tìm tài khoản theo Email hoặc Username. Không thấy thì trả về null.</summary>
        public Account? GetByLoginKey(string key)
        {
            // Ưu tiên khớp Email trước, phòng trường hợp hiếm một Username trùng với Email người khác
            const string sql = $@"
                SELECT TOP 1 {SelectColumns}
                FROM dbo.Account
                WHERE Email = @Key OR Username = @Key
                ORDER BY CASE WHEN Email = @Key THEN 0 ELSE 1 END;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Key", key);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }

        /// <summary>Tìm tài khoản theo mã. Không thấy thì trả về null.</summary>
        public Account? GetById(int accountId)
        {
            const string sql = $@"
                SELECT {SelectColumns}
                FROM dbo.Account
                WHERE AccountId = @AccountId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@AccountId", accountId);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }

        /// <summary>
        /// Kiểm tra Email đã tồn tại chưa (không phân biệt hoa thường theo collation mặc định).
        /// Khi sửa nhân viên, truyền excludeAccountId để bỏ qua chính tài khoản đó.
        /// </summary>
        public bool EmailExists(string email, int? excludeAccountId = null)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.Account
                WHERE Email = @Email
                  AND (@ExcludeId IS NULL OR AccountId <> @ExcludeId);";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
            cmd.Parameters.Add("@ExcludeId", SqlDbType.Int).Value = (object?)excludeAccountId ?? DBNull.Value;

            conn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        // ======================== ĐĂNG KÝ / MẬT KHẨU ========================

        /// <summary>
        /// Tạo tài khoản mới từ màn hình đăng ký. Username = Email.
        /// HourlyRate và IsActive dùng giá trị mặc định của bảng. Trả về false nếu bị trùng Email/Username.
        /// </summary>
        public bool RegisterAccount(string name, string email, string hash, string role)
        {
            const string sql = @"
                INSERT INTO dbo.Account (Username, Email, PasswordHash, DisplayName, Role)
                VALUES (@Email, @Email, @Hash, @Name, @Role);";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Email", email);
            cmd.Parameters.AddWithValue("@Hash", hash);
            cmd.Parameters.AddWithValue("@Name", name);
            cmd.Parameters.AddWithValue("@Role", role);

            conn.Open();
            return ExecuteNonQueryIgnoreDuplicate(cmd);
        }

        /// <summary>Đặt lại mật khẩu theo Email (quên mật khẩu). Trả về false nếu không có Email đó.</summary>
        public bool ResetPasswordByEmail(string email, string newHash)
        {
            const string sql = @"
                UPDATE dbo.Account
                SET PasswordHash = @Hash
                WHERE Email = @Email;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Hash", newHash);
            cmd.Parameters.AddWithValue("@Email", email);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        /// <summary>Cập nhật mật khẩu mới cho một tài khoản (đổi mật khẩu trong SettingsView).</summary>
        public bool UpdatePassword(int accountId, string newHash)
        {
            const string sql = @"
                UPDATE dbo.Account
                SET PasswordHash = @Hash
                WHERE AccountId = @AccountId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Hash", newHash);
            cmd.Parameters.AddWithValue("@AccountId", accountId);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        // ======================== QUẢN LÝ NHÂN SỰ ========================

        /// <summary>Lấy toàn bộ tài khoản (cả Staff lẫn Owner, cả đang hoạt động lẫn đã khóa), sắp theo mã.</summary>
        public List<Account> GetAllStaff()
        {
            const string sql = $@"
                SELECT {SelectColumns}
                FROM dbo.Account
                ORDER BY AccountId;";

            var list = new List<Account>();

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(Map(reader));
            }
            return list;
        }

        /// <summary>
        /// Thêm nhân viên mới. PasswordHash phải được băm sẵn ở Service.
        /// Username để trống thì lấy bằng Email. Trả về false nếu trùng Email/Username.
        /// </summary>
        public bool InsertStaff(Account account)
        {
            const string sql = @"
                INSERT INTO dbo.Account (Username, Email, PasswordHash, DisplayName, Phone, HourlyRate, Role, IsActive)
                VALUES (@Username, @Email, @Hash, @Name, @Phone, @HourlyRate, @Role, @IsActive);";

            string username = string.IsNullOrWhiteSpace(account.Username) ? account.Email : account.Username;

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Username", username);
            cmd.Parameters.AddWithValue("@Email", account.Email);
            cmd.Parameters.AddWithValue("@Hash", account.PasswordHash);
            cmd.Parameters.AddWithValue("@Name", account.DisplayName);
            cmd.Parameters.AddWithValue("@Phone", (object?)account.Phone ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@HourlyRate", account.HourlyRate);
            cmd.Parameters.AddWithValue("@Role", account.Role);
            cmd.Parameters.AddWithValue("@IsActive", account.IsActive);

            conn.Open();
            return ExecuteNonQueryIgnoreDuplicate(cmd);
        }

        /// <summary>
        /// Cập nhật hồ sơ nhân viên. KHÔNG đổi mật khẩu và Username
        /// (mật khẩu đổi riêng bằng UpdatePassword). Trả về false nếu không có tài khoản hoặc trùng Email.
        /// </summary>
        public bool UpdateStaff(Account account)
        {
            const string sql = @"
                UPDATE dbo.Account
                SET DisplayName = @Name,
                    Email       = @Email,
                    Phone       = @Phone,
                    HourlyRate  = @HourlyRate,
                    Role        = @Role,
                    IsActive    = @IsActive
                WHERE AccountId = @AccountId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Name", account.DisplayName);
            cmd.Parameters.AddWithValue("@Email", account.Email);
            cmd.Parameters.AddWithValue("@Phone", (object?)account.Phone ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@HourlyRate", account.HourlyRate);
            cmd.Parameters.AddWithValue("@Role", account.Role);
            cmd.Parameters.AddWithValue("@IsActive", account.IsActive);
            cmd.Parameters.AddWithValue("@AccountId", account.AccountId);

            conn.Open();
            return ExecuteNonQueryIgnoreDuplicate(cmd);
        }

        /// <summary>Khóa hoặc mở khóa tài khoản (không xóa hẳn để giữ lịch sử hóa đơn và chấm công).</summary>
        public bool ToggleActive(int accountId, bool isActive)
        {
            const string sql = @"
                UPDATE dbo.Account
                SET IsActive = @IsActive
                WHERE AccountId = @AccountId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@IsActive", isActive);
            cmd.Parameters.AddWithValue("@AccountId", accountId);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        // ======================== HÀM DÙNG CHUNG ========================

        /// <summary>Chuyển một dòng SqlDataReader thành đối tượng Account (đọc theo tên cột).</summary>
        private static Account Map(SqlDataReader r)
        {
            int phoneOrdinal = r.GetOrdinal("Phone");

            return new Account
            {
                AccountId = r.GetInt32(r.GetOrdinal("AccountId")),
                Username = r.GetString(r.GetOrdinal("Username")),
                Email = r.GetString(r.GetOrdinal("Email")),
                PasswordHash = r.GetString(r.GetOrdinal("PasswordHash")),
                DisplayName = r.GetString(r.GetOrdinal("DisplayName")),
                Phone = r.IsDBNull(phoneOrdinal) ? null : r.GetString(phoneOrdinal),
                HourlyRate = r.GetDecimal(r.GetOrdinal("HourlyRate")),
                Role = r.GetString(r.GetOrdinal("Role")),
                IsActive = r.GetBoolean(r.GetOrdinal("IsActive")),
                CreatedAt = r.GetDateTime(r.GetOrdinal("CreatedAt"))
            };
        }

        /// <summary>
        /// Chạy INSERT/UPDATE; nếu vi phạm ràng buộc UNIQUE thì trả về false thay vì ném lỗi
        /// (phòng trường hợp hai người cùng đăng ký một Email cùng lúc).
        /// Kết nối phải được mở trước khi gọi.
        /// </summary>
        private static bool ExecuteNonQueryIgnoreDuplicate(SqlCommand cmd)
        {
            try
            {
                return cmd.ExecuteNonQuery() > 0;
            }
            catch (SqlException ex) when (ex.Number == SqlUniqueConstraintViolation
                                          || ex.Number == SqlUniqueIndexViolation)
            {
                return false;
            }
        }
    }
}
