using System;
using System.Collections.Generic;
using System.Linq;
using CafeManagementSystem.Data;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Services
{
    /// <summary>
    /// Service xử lý nghiệp vụ Phân ca làm việc (WorkShift) dành cho Chủ quán.
    /// Thuộc trách nhiệm của Gia Huy (Bước 4: 04–06/12)
    /// </summary>
    public class ShiftService
    {
        private readonly WorkShiftDao _workShiftDao;
        private readonly AccountDao _accountDao;

        public ShiftService()
            : this(new WorkShiftDao(), new AccountDao())
        {
        }

        public ShiftService(WorkShiftDao workShiftDao, AccountDao accountDao)
        {
            _workShiftDao = workShiftDao;
            _accountDao = accountDao;
        }

        public List<Account> GetAssignableStaff()
        {
            EnsureOwnerAccess("xem danh sách nhân viên phân ca");
            return _accountDao.GetAllStaff()
                .Where(a => a.IsStaff && a.IsActive)
                .OrderBy(a => a.AccountId)
                .ToList();
        }

        public List<Account> GetAllStaffForFilter()
        {
            EnsureOwnerAccess("xem danh sách nhân viên đối soát");
            return _accountDao.GetAllStaff()
                .Where(a => a.IsStaff)
                .OrderBy(a => a.AccountId)
                .ToList();
        }

        public List<WorkShift> GetShifts(DateTime fromDate, DateTime toDate, int? accountId = null)
        {
            EnsureOwnerAccess("xem lịch phân ca làm việc");

            if (fromDate.Date > toDate.Date)
            {
                throw new ArgumentException("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            }

            return _workShiftDao.GetShifts(fromDate, toDate, accountId);
        }

        public bool CreateShift(WorkShift shift)
        {
            EnsureOwnerAccess("tạo ca làm việc");
            ValidateShift(shift, requireId: false);

            if (_workShiftDao.HasOverlappingShift(shift.AccountId, shift.ShiftDate, shift.StartTime, shift.EndTime))
            {
                throw new InvalidOperationException(
                    "Nhân viên này đã có ca làm việc trùng khung giờ trong ngày đã chọn.");
            }

            return _workShiftDao.Insert(shift);
        }

        public bool UpdateShift(WorkShift shift)
        {
            EnsureOwnerAccess("cập nhật ca làm việc");
            ValidateShift(shift, requireId: true);

            if (_workShiftDao.HasOverlappingShift(
                shift.AccountId,
                shift.ShiftDate,
                shift.StartTime,
                shift.EndTime,
                excludeWorkShiftId: shift.WorkShiftId))
            {
                throw new InvalidOperationException(
                    "Nhân viên này đã có ca làm việc khác trùng khung giờ trong ngày đã chọn.");
            }

            return _workShiftDao.Update(shift);
        }

        public bool UpdateShiftStatus(int workShiftId, string status)
        {
            EnsureOwnerAccess("cập nhật trạng thái ca làm việc");

            if (workShiftId <= 0)
            {
                throw new ArgumentException("Mã ca làm việc không hợp lệ.");
            }

            ValidateStatus(status);
            return _workShiftDao.UpdateStatus(workShiftId, status);
        }

        public bool DeleteShift(int workShiftId)
        {
            EnsureOwnerAccess("xóa ca làm việc");

            if (workShiftId <= 0)
            {
                throw new ArgumentException("Vui lòng chọn ca làm việc cần xóa.");
            }

            return _workShiftDao.Delete(workShiftId);
        }

        private static void EnsureOwnerAccess(string actionDescription)
        {
            if (!UserSession.IsOwner)
            {
                throw new UnauthorizedAccessException($"Chỉ Chủ quán mới có quyền {actionDescription}.");
            }
        }

        private static void ValidateShift(WorkShift? shift, bool requireId)
        {
            if (shift == null)
            {
                throw new ArgumentNullException(nameof(shift), "Thông tin ca làm việc không hợp lệ.");
            }

            if (requireId && shift.WorkShiftId <= 0)
            {
                throw new ArgumentException("Vui lòng chọn một ca làm việc trong bảng để cập nhật.");
            }

            if (shift.AccountId <= 0)
            {
                throw new ArgumentException("Vui lòng chọn nhân viên phụ trách ca làm.");
            }

            if (string.IsNullOrWhiteSpace(shift.ShiftName))
            {
                throw new ArgumentException("Tên ca làm việc không được để trống.");
            }

            if (shift.ShiftName.Trim().Length > 50)
            {
                throw new ArgumentException("Tên ca làm việc tối đa 50 ký tự.");
            }

            if (shift.StartTime < TimeSpan.Zero || shift.StartTime >= TimeSpan.FromDays(1)
                || shift.EndTime < TimeSpan.Zero || shift.EndTime >= TimeSpan.FromDays(1))
            {
                throw new ArgumentException("Khung giờ ca làm phải nằm trong khoảng 00:00 đến 23:59.");
            }

            if (shift.EndTime <= shift.StartTime)
            {
                throw new ArgumentException("Giờ kết thúc phải lớn hơn giờ bắt đầu.");
            }

            if (string.IsNullOrWhiteSpace(shift.Status))
            {
                shift.Status = WorkShift.StatusScheduled;
            }
            else
            {
                ValidateStatus(shift.Status);
            }
        }

        private static void ValidateStatus(string status)
        {
            if (status != WorkShift.StatusScheduled
                && status != WorkShift.StatusCompleted
                && status != WorkShift.StatusAbsent)
            {
                throw new ArgumentException("Trạng thái ca làm chỉ chấp nhận: Scheduled, Completed hoặc Absent.");
            }
        }
    }
}
