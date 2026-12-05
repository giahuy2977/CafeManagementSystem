using System;
using System.Collections.Generic;
using CafeManagementSystem.Data;
using CafeManagementSystem.Helpers;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Services
{
    /// <summary>
    /// Service xử lý nghiệp vụ Chấm công (Check-in / Check-out, tính giờ làm & lịch sử).
    /// Thuộc trách nhiệm của Gia Huy (Bước 4: 01–03/12)
    /// </summary>
    public class AttendanceService
    {
        private readonly AttendanceDao _attendanceDao;
        private readonly WorkShiftDao _workShiftDao;

        public AttendanceService()
            : this(new AttendanceDao(), new WorkShiftDao())
        {
        }

        public AttendanceService(AttendanceDao attendanceDao, WorkShiftDao workShiftDao)
        {
            _attendanceDao = attendanceDao;
            _workShiftDao = workShiftDao;
        }

        public int ResolveCurrentStaffAccountId()
        {
            if (UserSession.CurrentAccount != null && UserSession.CurrentAccount.AccountId > 0)
            {
                return UserSession.CurrentAccount.AccountId;
            }

            return _attendanceDao.GetDefaultStaffAccountId() ?? 0;
        }

        public WorkShift? GetTodayShift(int accountId)
        {
            if (accountId <= 0) return null;
            return _workShiftDao.GetTodayShiftByAccount(accountId);
        }

        public Attendance? GetOpenAttendance(int accountId)
        {
            if (accountId <= 0) return null;
            return _attendanceDao.GetOpenAttendance(accountId);
        }

        public decimal GetHourlyRate(int accountId)
        {
            if (accountId <= 0) return 0m;
            if (UserSession.CurrentAccount != null && UserSession.CurrentAccount.AccountId == accountId)
            {
                return UserSession.CurrentAccount.HourlyRate;
            }

            return _attendanceDao.GetHourlyRateByAccount(accountId);
        }

        public List<Attendance> GetMyHistory(int accountId, int month, int year)
        {
            if (accountId <= 0) return new List<Attendance>();

            var fromDate = new DateTime(year, month, 1);
            var toDate = fromDate.AddMonths(1).AddDays(-1);
            return _attendanceDao.GetHistory(fromDate, toDate, accountId);
        }

        public List<Attendance> GetAllHistory(DateTime fromDate, DateTime toDate, int? accountId = null)
        {
            if (!UserSession.IsOwner)
            {
                throw new UnauthorizedAccessException("Chỉ Chủ quán mới có quyền xem bảng chấm công toàn quán.");
            }

            if (fromDate.Date > toDate.Date)
            {
                throw new ArgumentException("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            }

            return _attendanceDao.GetHistory(fromDate, toDate, accountId);
        }

        public bool CheckIn(int accountId, string? note = null)
        {
            if (accountId <= 0)
            {
                throw new InvalidOperationException("Không xác định được tài khoản nhân viên để chấm công.");
            }

            var existingOpen = _attendanceDao.GetOpenAttendance(accountId);
            if (existingOpen != null)
            {
                throw new InvalidOperationException("Bạn đang trong ca làm việc, vui lòng Check-out trước khi Check-in lại.");
            }

            var todayShift = _workShiftDao.GetTodayShiftByAccount(accountId);
            return _attendanceDao.CheckIn(accountId, todayShift?.WorkShiftId, note);
        }

        public decimal CheckOut(int accountId)
        {
            if (accountId <= 0)
            {
                throw new InvalidOperationException("Không xác định được tài khoản nhân viên để tan ca.");
            }

            var openAttendance = _attendanceDao.GetOpenAttendance(accountId);
            if (openAttendance == null)
            {
                throw new InvalidOperationException("Hiện không có ca làm việc đang mở để Check-out.");
            }

            decimal workHours = Math.Max(0m, Math.Round((decimal)(DateTime.Now - openAttendance.CheckInTime).TotalHours, 2));
            bool updated = _attendanceDao.CheckOut(openAttendance.AttendanceId, workHours);
            if (!updated)
            {
                throw new InvalidOperationException("Không thể cập nhật giờ Check-out. Vui lòng thử lại.");
            }

            if (openAttendance.WorkShiftId.HasValue)
            {
                _workShiftDao.UpdateStatus(openAttendance.WorkShiftId.Value, WorkShift.StatusCompleted);
            }

            return workHours;
        }
    }
}
