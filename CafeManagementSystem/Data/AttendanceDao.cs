using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Data
{
    /// <summary>
    /// DAO truy xuất bảng Attendance (Chấm công nhân viên).
    /// Thuộc trách nhiệm của Gia Huy (Bước 2 & 3)
    /// </summary>
    public class AttendanceDao
    {
        public bool CheckIn(int accountId, int? workShiftId, string? note = null)
        {
            const string sql = @"
                INSERT INTO Attendance (AccountId, WorkShiftId, CheckInTime, WorkHours, Note)
                VALUES (@AccountId, @WorkShiftId, SYSDATETIME(), 0, @Note);";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@AccountId", accountId);
            cmd.Parameters.AddWithValue("@WorkShiftId", (object?)workShiftId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Note", string.IsNullOrWhiteSpace(note) ? DBNull.Value : note.Trim());

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool CheckOut(int attendanceId, decimal workHours)
        {
            const string sql = @"
                UPDATE Attendance
                SET CheckOutTime = SYSDATETIME(), WorkHours = @WorkHours
                WHERE AttendanceId = @AttendanceId AND CheckOutTime IS NULL;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@AttendanceId", attendanceId);
            cmd.Parameters.AddWithValue("@WorkHours", workHours);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public Attendance? GetOpenAttendance(int accountId)
        {
            const string sql = @"
                SELECT TOP 1
                    a.AttendanceId, a.AccountId, a.WorkShiftId, a.CheckInTime, a.CheckOutTime, a.WorkHours, a.Note,
                    acc.DisplayName AS StaffName,
                    acc.HourlyRate,
                    ISNULL(ws.ShiftName, N'Ngoài ca phân công') AS ShiftName
                FROM Attendance a
                INNER JOIN Account acc ON a.AccountId = acc.AccountId
                LEFT JOIN WorkShift ws ON a.WorkShiftId = ws.WorkShiftId
                WHERE a.AccountId = @AccountId AND a.CheckOutTime IS NULL
                ORDER BY a.CheckInTime DESC;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@AccountId", accountId);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapAttendance(reader);
            }
            return null;
        }

        public List<Attendance> GetHistory(DateTime fromDate, DateTime toDate, int? accountId = null)
        {
            const string sql = @"
                SELECT
                    a.AttendanceId, a.AccountId, a.WorkShiftId, a.CheckInTime, a.CheckOutTime, a.WorkHours, a.Note,
                    acc.DisplayName AS StaffName,
                    acc.HourlyRate,
                    ISNULL(ws.ShiftName, N'Ngoài ca phân công') AS ShiftName
                FROM Attendance a
                INNER JOIN Account acc ON a.AccountId = acc.AccountId
                LEFT JOIN WorkShift ws ON a.WorkShiftId = ws.WorkShiftId
                WHERE a.CheckInTime >= @FromDate
                  AND a.CheckInTime < @ToDateNextDay
                  AND (@AccountId IS NULL OR a.AccountId = @AccountId)
                ORDER BY a.CheckInTime DESC;";

            var list = new List<Attendance>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@FromDate", fromDate.Date);
            cmd.Parameters.AddWithValue("@ToDateNextDay", toDate.Date.AddDays(1));
            cmd.Parameters.AddWithValue("@AccountId", (object?)accountId ?? DBNull.Value);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapAttendance(reader));
            }
            return list;
        }

        public decimal GetHourlyRateByAccount(int accountId)
        {
            const string sql = @"
                SELECT TOP 1 HourlyRate
                FROM Account
                WHERE AccountId = @AccountId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@AccountId", accountId);

            conn.Open();
            var result = cmd.ExecuteScalar();
            return result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0m;
        }

        public int? GetDefaultStaffAccountId()
        {
            const string sql = @"
                SELECT TOP 1 AccountId
                FROM Account
                WHERE Role = N'Staff' AND IsActive = 1
                ORDER BY AccountId ASC;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            var result = cmd.ExecuteScalar();
            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : null;
        }

        internal static Attendance MapAttendance(SqlDataReader reader)
        {
            int workShiftOrd = reader.GetOrdinal("WorkShiftId");
            int checkOutOrd = reader.GetOrdinal("CheckOutTime");
            int noteOrd = reader.GetOrdinal("Note");

            return new Attendance
            {
                AttendanceId = reader.GetInt32(reader.GetOrdinal("AttendanceId")),
                AccountId = reader.GetInt32(reader.GetOrdinal("AccountId")),
                WorkShiftId = reader.IsDBNull(workShiftOrd) ? null : reader.GetInt32(workShiftOrd),
                CheckInTime = reader.GetDateTime(reader.GetOrdinal("CheckInTime")),
                CheckOutTime = reader.IsDBNull(checkOutOrd) ? null : reader.GetDateTime(checkOutOrd),
                WorkHours = reader.GetDecimal(reader.GetOrdinal("WorkHours")),
                Note = reader.IsDBNull(noteOrd) ? null : reader.GetString(noteOrd),
                StaffName = reader.GetString(reader.GetOrdinal("StaffName")),
                HourlyRate = reader.GetDecimal(reader.GetOrdinal("HourlyRate")),
                ShiftName = reader.GetString(reader.GetOrdinal("ShiftName"))
            };
        }
    }
}
