using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using CafeManagementSystem.Models;

namespace CafeManagementSystem.Data
{
    /// <summary>
    /// DAO truy xuất bảng WorkShift (Lịch phân ca làm việc).
    /// Thuộc trách nhiệm của Gia Huy (Bước 2 & 3)
    /// </summary>
    public class WorkShiftDao
    {
        public WorkShift? GetTodayShiftByAccount(int accountId)
        {
            const string sql = @"
                SELECT TOP 1 ws.WorkShiftId, ws.AccountId, ws.ShiftName, ws.ShiftDate, ws.StartTime, ws.EndTime, ws.Status,
                             acc.DisplayName AS StaffName
                FROM WorkShift ws
                INNER JOIN Account acc ON ws.AccountId = acc.AccountId
                WHERE ws.AccountId = @AccountId AND ws.ShiftDate = CAST(GETDATE() AS DATE)
                ORDER BY ws.StartTime ASC;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@AccountId", accountId);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapWorkShift(reader);
            }
            return null;
        }

        public List<WorkShift> GetShifts(DateTime fromDate, DateTime toDate, int? accountId = null)
        {
            const string sql = @"
                SELECT ws.WorkShiftId, ws.AccountId, ws.ShiftName, ws.ShiftDate, ws.StartTime, ws.EndTime, ws.Status,
                       acc.DisplayName AS StaffName
                FROM WorkShift ws
                INNER JOIN Account acc ON ws.AccountId = acc.AccountId
                WHERE ws.ShiftDate >= @FromDate
                  AND ws.ShiftDate <= @ToDate
                  AND (@AccountId IS NULL OR ws.AccountId = @AccountId)
                ORDER BY ws.ShiftDate DESC, ws.StartTime ASC;";

            var list = new List<WorkShift>();
            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@FromDate", SqlDbType.Date).Value = fromDate.Date;
            cmd.Parameters.Add("@ToDate", SqlDbType.Date).Value = toDate.Date;
            cmd.Parameters.Add("@AccountId", SqlDbType.Int).Value = (object?)accountId ?? DBNull.Value;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapWorkShift(reader));
            }
            return list;
        }

        public bool HasOverlappingShift(int accountId, DateTime shiftDate, TimeSpan startTime, TimeSpan endTime, int? excludeWorkShiftId = null)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM WorkShift
                WHERE AccountId = @AccountId
                  AND ShiftDate = @ShiftDate
                  AND (@ExcludeId IS NULL OR WorkShiftId <> @ExcludeId)
                  AND StartTime < @EndTime
                  AND EndTime > @StartTime;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@AccountId", SqlDbType.Int).Value = accountId;
            cmd.Parameters.Add("@ShiftDate", SqlDbType.Date).Value = shiftDate.Date;
            cmd.Parameters.Add("@StartTime", SqlDbType.Time).Value = startTime;
            cmd.Parameters.Add("@EndTime", SqlDbType.Time).Value = endTime;
            cmd.Parameters.Add("@ExcludeId", SqlDbType.Int).Value = (object?)excludeWorkShiftId ?? DBNull.Value;

            conn.Open();
            var count = Convert.ToInt32(cmd.ExecuteScalar());
            return count > 0;
        }

        public bool Insert(WorkShift shift)
        {
            const string sql = @"
                INSERT INTO WorkShift (AccountId, ShiftName, ShiftDate, StartTime, EndTime, Status)
                VALUES (@AccountId, @ShiftName, @ShiftDate, @StartTime, @EndTime, @Status);";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            AddShiftParameters(cmd, shift);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Update(WorkShift shift)
        {
            const string sql = @"
                UPDATE WorkShift
                SET AccountId = @AccountId,
                    ShiftName = @ShiftName,
                    ShiftDate = @ShiftDate,
                    StartTime = @StartTime,
                    EndTime = @EndTime,
                    Status = @Status
                WHERE WorkShiftId = @WorkShiftId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@WorkShiftId", shift.WorkShiftId);
            AddShiftParameters(cmd, shift);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool UpdateStatus(int workShiftId, string status)
        {
            const string sql = @"
                UPDATE WorkShift
                SET Status = @Status
                WHERE WorkShiftId = @WorkShiftId;";

            using var conn = DatabaseConnection.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@WorkShiftId", workShiftId);
            cmd.Parameters.AddWithValue("@Status", status);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Delete(int workShiftId)
        {
            const string detachAttendanceSql = @"
                UPDATE Attendance
                SET WorkShiftId = NULL
                WHERE WorkShiftId = @WorkShiftId;";

            const string deleteShiftSql = @"
                DELETE FROM WorkShift
                WHERE WorkShiftId = @WorkShiftId;";

            using var conn = DatabaseConnection.GetConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();
            try
            {
                using (var detachCmd = new SqlCommand(detachAttendanceSql, conn, trans))
                {
                    detachCmd.Parameters.AddWithValue("@WorkShiftId", workShiftId);
                    detachCmd.ExecuteNonQuery();
                }

                int rows;
                using (var deleteCmd = new SqlCommand(deleteShiftSql, conn, trans))
                {
                    deleteCmd.Parameters.AddWithValue("@WorkShiftId", workShiftId);
                    rows = deleteCmd.ExecuteNonQuery();
                }

                trans.Commit();
                return rows > 0;
            }
            catch
            {
                trans.Rollback();
                throw;
            }
        }

        private static void AddShiftParameters(SqlCommand cmd, WorkShift shift)
        {
            cmd.Parameters.AddWithValue("@AccountId", shift.AccountId);
            cmd.Parameters.AddWithValue("@ShiftName", shift.ShiftName.Trim());
            cmd.Parameters.AddWithValue("@ShiftDate", shift.ShiftDate.Date);
            cmd.Parameters.AddWithValue("@StartTime", shift.StartTime);
            cmd.Parameters.AddWithValue("@EndTime", shift.EndTime);
            cmd.Parameters.AddWithValue("@Status", string.IsNullOrWhiteSpace(shift.Status) ? WorkShift.StatusScheduled : shift.Status);
        }

        private static WorkShift MapWorkShift(SqlDataReader reader)
        {
            return new WorkShift
            {
                WorkShiftId = reader.GetInt32(reader.GetOrdinal("WorkShiftId")),
                AccountId = reader.GetInt32(reader.GetOrdinal("AccountId")),
                ShiftName = reader.GetString(reader.GetOrdinal("ShiftName")),
                ShiftDate = reader.GetDateTime(reader.GetOrdinal("ShiftDate")),
                StartTime = reader.GetTimeSpan(reader.GetOrdinal("StartTime")),
                EndTime = reader.GetTimeSpan(reader.GetOrdinal("EndTime")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                StaffName = reader.IsDBNull(reader.GetOrdinal("StaffName"))
                    ? string.Empty
                    : reader.GetString(reader.GetOrdinal("StaffName"))
            };
        }
    }
}
