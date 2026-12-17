using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace QuanLySanBongWpf.DataAccess
{
    public static class DbHelper
    {
        private static readonly object _syncLock = new object();
        private static string _resolvedConnectionString;

        public static string ConfiguredConnectionString
        {
            get
            {
                var settings = ConfigurationManager.ConnectionStrings["QuanLySanBongDb"];
                if (settings == null || string.IsNullOrWhiteSpace(settings.ConnectionString))
                    throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối 'QuanLySanBongDb' trong App.config.");
                return settings.ConnectionString;
            }
        }

        public static string ConnectionString
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(_resolvedConnectionString))
                    return _resolvedConnectionString;
                return ResolveWorkingConnectionString();
            }
        }

        public static string ResolveWorkingConnectionString()
        {
            lock (_syncLock)
            {
                if (!string.IsNullOrWhiteSpace(_resolvedConnectionString))
                    return _resolvedConnectionString;

                string primary = ConfiguredConnectionString;
                if (TryOpenQuick(primary, 3))
                {
                    _resolvedConnectionString = primary;
                    return primary;
                }

                // Tự động dò các SQL Server instance phổ biến trên máy khác (máy giảng viên/phòng máy)
                var baseBuilder = new SqlConnectionStringBuilder(primary);
                string dbName = string.IsNullOrWhiteSpace(baseBuilder.InitialCatalog)
                    ? "QuanLySanBong"
                    : baseBuilder.InitialCatalog;

                var candidates = new List<string>
                {
                    @".\SQLEXPRESS",
                    ".",
                    "(local)",
                    @"(localdb)\MSSQLLocalDB",
                    @"localhost\SQLEXPRESS"
                };

                foreach (string server in candidates)
                {
                    if (string.Equals(server, baseBuilder.DataSource, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var alt = new SqlConnectionStringBuilder(primary)
                    {
                        DataSource = server,
                        InitialCatalog = dbName,
                        ConnectTimeout = 3
                    };
                    if (TryOpenQuick(alt.ConnectionString, 3))
                    {
                        alt.ConnectTimeout = baseBuilder.ConnectTimeout > 0 ? baseBuilder.ConnectTimeout : 15;
                        _resolvedConnectionString = alt.ConnectionString;
                        return _resolvedConnectionString;
                    }
                }

                // Không dò thấy server dự phòng -> trả về chuỗi gốc để báo lỗi rõ ràng
                return primary;
            }
        }

        public static void ResetCachedConnection()
        {
            lock (_syncLock) { _resolvedConnectionString = null; }
        }

        private static bool TryOpenQuick(string connStr, int timeoutSeconds)
        {
            try
            {
                var sb = new SqlConnectionStringBuilder(connStr) { ConnectTimeout = timeoutSeconds };
                using (var conn = new SqlConnection(sb.ConnectionString))
                {
                    conn.Open();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static SqlConnection GetConnection() => new SqlConnection(ConnectionString);

        public static void SafeRollback(SqlTransaction tran)
        {
            try
            {
                if (tran != null && tran.Connection != null)
                    tran.Rollback();
            }
            catch { /* SQL Server đã tự rollback giao dịch */ }
        }

        public static bool TestConnection(out string message)
        {
            try
            {
                ResetCachedConnection();
                using (var conn = GetConnection())
                {
                    conn.Open();
                    message = $"Kết nối SQL Server thành công ({conn.DataSource} / {conn.Database}).";
                    return true;
                }
            }
            catch (Exception ex)
            {
                message = "Không thể kết nối SQL Server (đã tự dò chuỗi App.config và các instance cục bộ): " + ex.Message;
                return false;
            }
        }

        public static DataTable ExecuteQuery(string sql, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            using (var conn = GetConnection())
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null && parameters.Length > 0) cmd.Parameters.AddRange(parameters);
                using (var adapter = new SqlDataAdapter(cmd)) adapter.Fill(dt);
            }
            return dt;
        }

        public static DataTable ExecuteStoredProcQuery(string procName, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            using (var conn = GetConnection())
            using (var cmd = new SqlCommand(procName, conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                if (parameters != null && parameters.Length > 0) cmd.Parameters.AddRange(parameters);
                using (var adapter = new SqlDataAdapter(cmd)) adapter.Fill(dt);
            }
            return dt;
        }

        public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
        {
            using (var conn = GetConnection())
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null && parameters.Length > 0) cmd.Parameters.AddRange(parameters);
                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public static object ExecuteScalar(string sql, params SqlParameter[] parameters)
        {
            using (var conn = GetConnection())
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null && parameters.Length > 0) cmd.Parameters.AddRange(parameters);
                conn.Open();
                return cmd.ExecuteScalar();
            }
        }
    }
}
