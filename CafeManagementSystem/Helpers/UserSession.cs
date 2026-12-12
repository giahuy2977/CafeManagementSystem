using System;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Helpers
{
    public static class UserSession
    {
        private static Account? _currentAccount;

        public static Account? CurrentAccount
        {
            get => _currentAccount;
            private set
            {
                _currentAccount = value;
                SessionChanged?.Invoke();
            }
        }

        public static string DisplayName => CurrentAccount?.DisplayName ?? string.Empty;
        public static event Action? SessionChanged;

        public static bool IsLoggedIn => CurrentAccount != null;
        public static bool IsOwner => CurrentAccount?.IsOwner ?? false;
        public static bool IsStaff => CurrentAccount?.IsStaff ?? false;

        public static void StartSession(Account account)
        {
            ArgumentNullException.ThrowIfNull(account);
            CurrentAccount = account;
        }

        public static void UpdateCurrentAccount(Account updated)
        {
            if (updated == null || _currentAccount == null || _currentAccount.AccountId != updated.AccountId)
            {
                return;
            }

            _currentAccount.DisplayName = updated.DisplayName;
            _currentAccount.Email = updated.Email;
            _currentAccount.Phone = updated.Phone;
            _currentAccount.HourlyRate = updated.HourlyRate;
            _currentAccount.Role = updated.Role;
            _currentAccount.IsActive = updated.IsActive;
            SessionChanged?.Invoke();
        }

        public static void ClearSession()
        {
            CurrentAccount = null;
        }
    }
}
