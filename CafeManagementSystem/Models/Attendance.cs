using System;

namespace CafeManagementSystem.Models
{
    public class Attendance
    {
        public int AttendanceId { get; set; }
        public int AccountId { get; set; }
        public int? WorkShiftId { get; set; }
        public DateTime CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public decimal WorkHours { get; set; }
        public string? Note { get; set; }

        // Thuộc tính phụ trợ hiển thị trên bảng chấm công (lấy qua SQL JOIN)
        public string StaffName { get; set; } = string.Empty;
        public string ShiftName { get; set; } = string.Empty;
        public decimal HourlyRate { get; set; }

        // Thuộc tính phụ trợ định dạng hiển thị cho DataGrid (AttendanceView & ShiftManagementView)
        public string StaffCode => $"NV{AccountId:D3}";
        public string Date => CheckInTime.ToString("dd/MM/yyyy");
        public string CheckInTimeText => CheckInTime.ToString("HH:mm");
        public string CheckOutTimeText => CheckOutTime.HasValue ? CheckOutTime.Value.ToString("HH:mm") : "--:--";
        public string Status => CheckOutTime.HasValue ? "Đã tan ca" : "Đang trong ca";
        public decimal ShiftWage => Math.Round(WorkHours * HourlyRate, 0);
    }
}
