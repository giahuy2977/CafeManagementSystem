using System;
using System.Collections.Generic;
using System.Data;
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
        private const int SqlUniqueConstraintViolation = 2627;
        private const int SqlUniqueIndexViolation = 2601;

        public bool CheckIn(int accountId, int? workShiftId, string? note = null)
        {
            return CheckInTransaction(accountId, workShiftId, note);
        }

        /// <summary>
        /// Check-in an toàn bằng SqlTransaction + UPDLOCK/HOLDLOCK chống mở trùng 2 ca đồng thời.
        /// </summary>
        public bool CheckInTransaction(int accountId, int? workShiftId, string? note = null)
        {
            const string checkSql = @"
                SELECT TOP 1 AttendanceId
                FROM Attendance WITH (UPDLOCK, HOLDLOCK)
                WHERE AccountId = @AccountId AND CheckOutTime IS NULL;";

            const string insertSql = @"
                INSERT INTO Attendance (AccountId, WorkShiftId, CheckInTime, WorkHours, Note)
                VALUES (@AccountId, @WorkShiftId, SYSDATETIME(), 0, @Note);";

            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();
            try
            {
                using (var checkCmd = new SqlCommand(checkSql, conn, trans))
                {
                    checkCmd.Parameters.Add("@AccountId", SqlDbType.Int).Value = accountId;
                    object? openId = checkCmd.ExecuteScalar();
                    if (openId != null && openId != DBNull.Value)
                    {
                        trans.Rollback();
                        throw new InvalidOperationException(
                            "Bạn đang trong ca làm việc, vui lòng Check-out trước khi Check-in lại.");
                    }
                }

                using var insertCmd = new SqlCommand(insertSql, conn, trans);
                insertCmd.Parameters.Add("@AccountId", SqlDbType.Int).Value = accountId;
                insertCmd.Parameters.Add("@WorkShiftId", SqlDbType.Int).Value = (object?)workShiftId ?? DBNull.Value;
                insertCmd.Parameters.Add("@Note", SqlDbType.NVarChar, 255).Value =
                    string.IsNullOrWhiteSpace(note) ? DBNull.Value : note.Trim();

                bool inserted = insertCmd.ExecuteNonQuery() > 0;
                trans.Commit();
                return inserted;
            }
            catch (SqlException ex) when (ex.Number == SqlUniqueConstraintViolation || ex.Number == SqlUniqueIndexViolation)
            {
                try { trans.Rollback(); } catch { }
                throw new InvalidOperationException(
                    "Bạn đang trong ca làm việc, vui lòng Check-out trước khi Check-in lại.", ex);
            }
            catch
            {
                try { trans.Rollback(); } catch { }
                throw;
            }
        }

        /// <summary>
        /// Check-out và tính WorkHours trực tiếp theo đồng hồ SQL Server (SYSDATETIME) để tránh lệch giờ client/server.
        /// </summary>
        public decimal? CheckOutWithServerTime(int attendanceId)
        {
            const string sql = @"
                UPDATE Attendance
                SET CheckOutTime = SYSDATETIME(),
                    WorkHours = CAST(
                        CASE
                            WHEN DATEDIFF(SECOND, CheckInTime, SYSDATETIME()) > 0
                            THEN ROUND(DATEDIFF(SECOND, CheckInTime, SYSDATETIME()) / 3600.0, 2)
                            ELSE 0
                        END AS DECIMAL(5,2))
                OUTPUT INSERTED.WorkHours
                WHERE AttendanceId = @AttendanceId AND CheckOutTime IS NULL;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@AttendanceId", SqlDbType.Int).Value = attendanceId;

            conn.Open();
            object? result = cmd.ExecuteScalar();
            return result != null && result != DBNull.Value ? Convert.ToDecimal(result) : null;
        }

        public bool CheckOut(int attendanceId, decimal workHours)
        {
            const string sql = @"
                UPDATE Attendance
                SET CheckOutTime = SYSDATETIME(), WorkHours = @WorkHours
                WHERE AttendanceId = @AttendanceId AND CheckOutTime IS NULL;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add("@AttendanceId", SqlDbType.Int).Value = attendanceId;
            cmd.Parameters.Add("@WorkHours", SqlDbType.Decimal).Value = workHours;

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
            cmd.Parameters.Add("@AccountId", SqlDbType.Int).Value = accountId;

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
            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime2).Value = fromDate.Date;
            cmd.Parameters.Add("@ToDateNextDay", SqlDbType.DateTime2).Value = toDate.Date.AddDays(1);
            cmd.Parameters.Add("@AccountId", SqlDbType.Int).Value = (object?)accountId ?? DBNull.Value;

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
            cmd.Parameters.Add("@AccountId", SqlDbType.Int).Value = accountId;

            conn.Open();
            var result = cmd.ExecuteScalar();
            return result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0m;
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
