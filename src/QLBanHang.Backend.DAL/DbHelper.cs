using System;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace QLBanHang.Backend.DAL
{
    public static class DbHelper
    {
        private const string ConnectionName = "QLBanHangConnection";
        private static string _connectionString;

        public static void Configure(IConfiguration configuration)
        {
            if (configuration == null)
                throw new ArgumentNullException(nameof(configuration));

            string connStr = configuration.GetConnectionString(ConnectionName);
            if (string.IsNullOrWhiteSpace(connStr))
            {
                throw new InvalidOperationException(
                    "Không tìm thấy chuỗi kết nối 'ConnectionStrings:" + ConnectionName + "' trong appsettings.json.");
            }
            _connectionString = connStr;
        }

        public static void Configure(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Chuỗi kết nối không hợp lệ.", nameof(connectionString));
            _connectionString = connectionString;
        }

        public static string GetConnectionString()
        {
            if (string.IsNullOrWhiteSpace(_connectionString))
            {
                throw new InvalidOperationException(
                    "DbHelper chưa được cấu hình chuỗi kết nối. Hãy gọi DbHelper.Configure(configuration) khi khởi động ứng dụng.");
            }
            return _connectionString;
        }

        public static SqlConnection CreateConnection()
        {
            return new SqlConnection(GetConnectionString());
        }

        public static SqlConnection CreateMasterConnection()
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(GetConnectionString());
            builder.InitialCatalog = "master";
            builder.Pooling = false;
            return new SqlConnection(builder.ConnectionString);
        }

        public static string GetDatabaseName()
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(GetConnectionString());
            return string.IsNullOrWhiteSpace(builder.InitialCatalog) ? "QLBanHangTapHoa" : builder.InitialCatalog;
        }

        public static DataTable ExecuteDataTable(string sql, params SqlParameter[] parameters)
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                conn.Open();
                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(dt);
                }
            }
            return dt;
        }

        public static object ExecuteScalar(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                conn.Open();
                return cmd.ExecuteScalar();
            }
        }

        public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public static object DbNullOrValue(object value)
        {
            if (value == null) return DBNull.Value;
            string str = value as string;
            if (str != null && string.IsNullOrWhiteSpace(str)) return DBNull.Value;
            return value;
        }

        public static string GetString(IDataRecord r, string col)
        {
            int idx = r.GetOrdinal(col);
            return r.IsDBNull(idx) ? null : r.GetString(idx);
        }

        public static int GetInt(IDataRecord r, string col)
        {
            int idx = r.GetOrdinal(col);
            return r.IsDBNull(idx) ? 0 : Convert.ToInt32(r.GetValue(idx));
        }

        public static int? GetNullableInt(IDataRecord r, string col)
        {
            int idx = r.GetOrdinal(col);
            return r.IsDBNull(idx) ? (int?)null : Convert.ToInt32(r.GetValue(idx));
        }

        public static long GetLong(IDataRecord r, string col)
        {
            int idx = r.GetOrdinal(col);
            return r.IsDBNull(idx) ? 0L : Convert.ToInt64(r.GetValue(idx));
        }

        public static decimal GetDecimal(IDataRecord r, string col)
        {
            int idx = r.GetOrdinal(col);
            return r.IsDBNull(idx) ? 0m : Convert.ToDecimal(r.GetValue(idx));
        }

        public static bool GetBool(IDataRecord r, string col)
        {
            int idx = r.GetOrdinal(col);
            return !r.IsDBNull(idx) && Convert.ToBoolean(r.GetValue(idx));
        }

        public static DateTime GetDateTime(IDataRecord r, string col)
        {
            int idx = r.GetOrdinal(col);
            return r.IsDBNull(idx) ? DateTime.MinValue : Convert.ToDateTime(r.GetValue(idx));
        }

        public static DateTime? GetNullableDateTime(IDataRecord r, string col)
        {
            int idx = r.GetOrdinal(col);
            return r.IsDBNull(idx) ? (DateTime?)null : Convert.ToDateTime(r.GetValue(idx));
        }
    }
}
