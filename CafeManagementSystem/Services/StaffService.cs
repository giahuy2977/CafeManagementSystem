using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CafeManagementSystem.Data;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Services
{
    /// <summary>
    /// Tầng nghiệp vụ quản lý nhân sự (chỉ dành cho Chủ quán):
    /// kiểm tra quyền Owner, validate thông tin và điều phối AccountDao.
    /// </summary>
    public class StaffService
    {
        private const int MinPasswordLength = 6;

        private static readonly Regex EmailRegex =
            new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        private static readonly Regex PhoneRegex =
            new(@"^[0-9+\-\s]{8,20}$", RegexOptions.Compiled);

        private readonly AccountDao _accountDao;

        public StaffService() : this(new AccountDao())
        {
        }

        public StaffService(AccountDao accountDao)
        {
            _accountDao = accountDao;
        }

        public List<Account> GetAllStaff()
        {
            EnsureOwnerPermission();
            return _accountDao.GetAllStaff();
        }

        public List<Account> SearchStaff(string? keyword, bool? isActive = null)
        {
            EnsureOwnerPermission();
            List<Account> all = _accountDao.GetAllStaff();

            IEnumerable<Account> query = all;

            if (isActive.HasValue)
            {
                query = query.Where(a => a.IsActive == isActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim();
                query = query.Where(a =>
                    a.DisplayName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    a.Email.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(a.Phone) && a.Phone.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    a.StaffCode.Contains(kw, StringComparison.OrdinalIgnoreCase));
            }

            return query.ToList();
        }

        public void CreateStaff(Account account, string plainPassword)
        {
            EnsureOwnerPermission();
            ArgumentNullException.ThrowIfNull(account);

            ValidateStaffInput(account, isNew: true, plainPassword);

            string normalizedEmail = account.Email.Trim().ToLowerInvariant();
            if (_accountDao.EmailExists(normalizedEmail))
            {
                throw new InvalidOperationException("Email này đã tồn tại trong hệ thống.");
            }

            var newAccount = new Account
            {
                Username = string.IsNullOrWhiteSpace(account.Username) ? normalizedEmail : account.Username.Trim(),
                Email = normalizedEmail,
                PasswordHash = PasswordHelper.Hash(plainPassword),
                DisplayName = account.DisplayName.Trim(),
                Phone = string.IsNullOrWhiteSpace(account.Phone) ? null : account.Phone.Trim(),
                HourlyRate = account.HourlyRate,
                Role = NormalizeRole(account.Role),
                IsActive = account.IsActive
            };

            if (!_accountDao.InsertStaff(newAccount))
            {
                throw new InvalidOperationException("Không thể thêm nhân viên mới (Email hoặc Username đã tồn tại).");
            }
        }

        public void UpdateStaff(Account account, string? newPlainPassword = null)
        {
            EnsureOwnerPermission();
            ArgumentNullException.ThrowIfNull(account);

            if (account.AccountId <= 0)
            {
                throw new InvalidOperationException("Vui lòng chọn nhân viên cần cập nhật.");
            }

            ValidateStaffInput(account, isNew: false, newPlainPassword);

            string normalizedEmail = account.Email.Trim().ToLowerInvariant();
            if (_accountDao.EmailExists(normalizedEmail, account.AccountId))
            {
                throw new InvalidOperationException("Email này đã được sử dụng bởi tài khoản khác.");
            }

            string normalizedRole = NormalizeRole(account.Role);

            if (UserSession.CurrentAccount != null &&
                UserSession.CurrentAccount.AccountId == account.AccountId)
            {
                if (!account.IsActive)
                {
                    throw new InvalidOperationException("Không thể tự khóa tài khoản đang đăng nhập.");
                }

                if (normalizedRole != Account.RoleOwner)
                {
                    throw new InvalidOperationException("Không thể tự hạ vai trò tài khoản Chủ quán đang đăng nhập.");
                }
            }

            var updatedAccount = new Account
            {
                AccountId = account.AccountId,
                Email = normalizedEmail,
                DisplayName = account.DisplayName.Trim(),
                Phone = string.IsNullOrWhiteSpace(account.Phone) ? null : account.Phone.Trim(),
                HourlyRate = account.HourlyRate,
                Role = normalizedRole,
                IsActive = account.IsActive
            };

            if (!_accountDao.UpdateStaff(updatedAccount))
            {
                throw new InvalidOperationException("Không thể cập nhật thông tin nhân viên.");
            }

            if (UserSession.CurrentAccount != null && UserSession.CurrentAccount.AccountId == account.AccountId)
            {
                UserSession.UpdateCurrentAccount(updatedAccount);
            }

            if (!string.IsNullOrEmpty(newPlainPassword))
            {
                string newHash = PasswordHelper.Hash(newPlainPassword);
                if (!_accountDao.UpdatePassword(account.AccountId, newHash))
                {
                    throw new InvalidOperationException("Đã cập nhật hồ sơ nhưng không đặt lại được mật khẩu.");
                }

                if (UserSession.CurrentAccount != null && UserSession.CurrentAccount.AccountId == account.AccountId)
                {
                    UserSession.CurrentAccount.PasswordHash = newHash;
                }
            }
        }

        public bool ToggleLock(int accountId)
        {
            EnsureOwnerPermission();

            if (accountId <= 0)
            {
                throw new InvalidOperationException("Vui lòng chọn nhân viên cần khóa/mở khóa.");
            }

            if (UserSession.CurrentAccount != null && UserSession.CurrentAccount.AccountId == accountId)
            {
                throw new InvalidOperationException("Không thể tự khóa tài khoản đang đăng nhập.");
            }

            Account? existing = _accountDao.GetById(accountId);
            if (existing == null)
            {
                throw new InvalidOperationException("Không tìm thấy tài khoản nhân viên.");
            }

            bool nextActive = !existing.IsActive;
            if (!_accountDao.ToggleActive(accountId, nextActive))
            {
                throw new InvalidOperationException("Không thể thay đổi trạng thái tài khoản.");
            }

            return nextActive;
        }

        private static void EnsureOwnerPermission()
        {
            if (!UserSession.IsOwner)
            {
                throw new UnauthorizedAccessException("Chỉ Chủ quán mới có quyền quản lý nhân sự.");
            }
        }

        private static void ValidateStaffInput(Account account, bool isNew, string? plainPassword)
        {
            if (string.IsNullOrWhiteSpace(account.DisplayName))
            {
                throw new InvalidOperationException("Vui lòng nhập họ và tên nhân viên.");
            }

            if (string.IsNullOrWhiteSpace(account.Email) || !EmailRegex.IsMatch(account.Email.Trim()))
            {
                throw new InvalidOperationException("Email không hợp lệ.");
            }

            if (!string.IsNullOrWhiteSpace(account.Phone) && !PhoneRegex.IsMatch(account.Phone.Trim()))
            {
                throw new InvalidOperationException("Số điện thoại không hợp lệ.");
            }

            if (account.HourlyRate < 0)
            {
                throw new InvalidOperationException("Mức lương theo giờ phải lớn hơn hoặc bằng 0.");
            }

            if (isNew)
            {
                if (string.IsNullOrEmpty(plainPassword) || plainPassword.Length < MinPasswordLength)
                {
                    throw new InvalidOperationException($"Mật khẩu khởi tạo phải có ít nhất {MinPasswordLength} ký tự.");
                }
            }
            else if (!string.IsNullOrEmpty(plainPassword) && plainPassword.Length < MinPasswordLength)
            {
                throw new InvalidOperationException($"Mật khẩu đặt lại phải có ít nhất {MinPasswordLength} ký tự.");
            }
        }

        private static string NormalizeRole(string? role)
        {
            if (string.Equals(role?.Trim(), Account.RoleOwner, StringComparison.OrdinalIgnoreCase))
            {
                return Account.RoleOwner;
            }

            if (string.Equals(role?.Trim(), Account.RoleStaff, StringComparison.OrdinalIgnoreCase))
            {
                return Account.RoleStaff;
            }

            throw new InvalidOperationException("Vai trò tài khoản không hợp lệ.");
        }
    }
}
