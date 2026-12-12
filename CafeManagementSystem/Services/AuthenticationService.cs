using System;
using System.Linq;
using System.Text.RegularExpressions;
using CafeManagementSystem.Data;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Services
{
    /// <summary>
    /// Tầng nghiệp vụ xác thực: kiểm tra dữ liệu nhập, đối chiếu mật khẩu (PasswordHelper),
    /// kiểm tra khóa tài khoản và vai trò, rồi ghi/xóa UserSession.
    /// Khi vi phạm quy tắc, các hàm ném InvalidOperationException với thông báo tiếng Việt
    /// để ViewModel hiển thị trực tiếp lên giao diện.
    /// </summary>
    public class AuthenticationService
    {
        private const int MinPasswordLength = 6;

        // Chặn tự đăng ký quyền Owner từ màn hình Login (chỉ cho phép nếu DB chưa có Chủ quán hoạt động nào).
        private const bool AllowOwnerSelfRegistration = false;

        private static readonly Regex EmailRegex =
            new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        private readonly AccountDao _accountDao;

        public AuthenticationService() : this(new AccountDao())
        {
        }

        public AuthenticationService(AccountDao accountDao)
        {
            _accountDao = accountDao;
        }

        // ======================== ĐĂNG NHẬP / ĐĂNG XUẤT ========================

        /// <summary>
        /// Xác thực tài khoản. loginKey là Email hoặc Username; selectedRole là vai trò đang chọn
        /// ở nút gạt trên LoginWindow ("Staff" hoặc "Owner"). Thành công thì ghi UserSession và trả về tài khoản.
        /// </summary>
        public Account Login(string loginKey, string password, string selectedRole)
        {
            if (string.IsNullOrWhiteSpace(loginKey) || string.IsNullOrEmpty(password))
                throw new InvalidOperationException("Vui lòng nhập tài khoản và mật khẩu.");

            Account? account = _accountDao.GetByLoginKey(loginKey.Trim());

            // Sai tài khoản và sai mật khẩu dùng chung một thông báo để không lộ tài khoản có tồn tại hay không
            if (account == null || !PasswordHelper.Verify(password, account.PasswordHash))
                throw new InvalidOperationException("Sai tài khoản hoặc mật khẩu.");

            if (!account.IsActive)
                throw new InvalidOperationException("Tài khoản đã bị khóa. Vui lòng liên hệ chủ quán.");

            if (!string.Equals(account.Role?.Trim(), selectedRole?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                // Nêu tên vai trò người dùng ĐANG CHỌN (không phải vai trò thật của tài khoản)
                bool pickedOwner = string.Equals(selectedRole?.Trim(), Account.RoleOwner, StringComparison.OrdinalIgnoreCase);
                throw new InvalidOperationException(
                    $"Tài khoản này không thuộc vai trò {(pickedOwner ? "Chủ quán" : "Nhân viên")}. Hãy chọn đúng vai trò.");
            }

            UserSession.StartSession(account);
            return account;
        }

        /// <summary>Đăng xuất: xóa phiên làm việc hiện tại.</summary>
        public void Logout()
        {
            UserSession.ClearSession();
        }

        // ======================== ĐĂNG KÝ ========================

        /// <summary>Tạo tài khoản mới (Username = Email). Role là "Staff" hoặc "Owner".</summary>
        public void Register(string name, string email, string password, string role)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("Vui lòng nhập họ tên.");

            string normalizedEmail = NormalizeEmail(email);
            ValidatePassword(password);

            string normalizedRole = NormalizeRole(role);
            if (normalizedRole == Account.RoleOwner && !AllowOwnerSelfRegistration)
            {
                bool hasActiveOwner = _accountDao.GetAllStaff().Any(a => a.IsOwner && a.IsActive);
                if (hasActiveOwner)
                {
                    throw new InvalidOperationException(
                        "Không thể tự đăng ký tài khoản Chủ quán. Vui lòng liên hệ Chủ quán hiện tại để được cấp tài khoản.");
                }
            }

            if (_accountDao.EmailExists(normalizedEmail))
                throw new InvalidOperationException("Email này đã được đăng ký.");

            bool created = _accountDao.RegisterAccount(
                name.Trim(), normalizedEmail, PasswordHelper.Hash(password), normalizedRole);

            // false nghĩa là bị trùng khóa ngay lúc ghi (hai người đăng ký cùng Email một lúc)
            if (!created)
                throw new InvalidOperationException("Email này đã được đăng ký.");
        }

        // ======================== MẬT KHẨU ========================

        /// <summary>Quên mật khẩu: đặt lại mật khẩu theo Email đã đăng ký.</summary>
        public void ResetPassword(string email, string newPassword)
        {
            string normalizedEmail = NormalizeEmail(email);
            ValidatePassword(newPassword);

            bool updated = _accountDao.ResetPasswordByEmail(normalizedEmail, PasswordHelper.Hash(newPassword));
            if (!updated)
                throw new InvalidOperationException("Email này chưa được đăng ký.");
        }

        /// <summary>Đổi mật khẩu của tài khoản đang đăng nhập (SettingsView). Phải đúng mật khẩu cũ.</summary>
        public void ChangePassword(string oldPassword, string newPassword)
        {
            Account? current = UserSession.CurrentAccount;
            if (current == null)
                throw new InvalidOperationException("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");

            if (string.IsNullOrEmpty(oldPassword))
                throw new InvalidOperationException("Vui lòng nhập mật khẩu hiện tại.");

            if (!PasswordHelper.Verify(oldPassword, current.PasswordHash))
                throw new InvalidOperationException("Mật khẩu hiện tại không đúng.");

            ValidatePassword(newPassword);

            if (oldPassword == newPassword)
                throw new InvalidOperationException("Mật khẩu mới phải khác mật khẩu hiện tại.");

            string newHash = PasswordHelper.Hash(newPassword);
            if (!_accountDao.UpdatePassword(current.AccountId, newHash))
                throw new InvalidOperationException("Không đổi được mật khẩu. Vui lòng thử lại.");

            // Cập nhật hash trong bộ nhớ, nếu không lần đổi mật khẩu kế tiếp cùng phiên sẽ so với hash cũ
            current.PasswordHash = newHash;
        }

        // ======================== HÀM KIỂM TRA DÙNG CHUNG ========================

        private static string NormalizeEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new InvalidOperationException("Vui lòng nhập email.");

            string normalized = email.Trim().ToLowerInvariant();
            if (!EmailRegex.IsMatch(normalized))
                throw new InvalidOperationException("Email không hợp lệ.");

            return normalized;
        }

        private static void ValidatePassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
                throw new InvalidOperationException($"Mật khẩu phải có ít nhất {MinPasswordLength} ký tự.");
        }

        private static string NormalizeRole(string role)
        {
            if (string.Equals(role?.Trim(), Account.RoleOwner, StringComparison.OrdinalIgnoreCase))
                return Account.RoleOwner;
            if (string.Equals(role?.Trim(), Account.RoleStaff, StringComparison.OrdinalIgnoreCase))
                return Account.RoleStaff;

            throw new InvalidOperationException("Vai trò không hợp lệ.");
        }
    }
}
