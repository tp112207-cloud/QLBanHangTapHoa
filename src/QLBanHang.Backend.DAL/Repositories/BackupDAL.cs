using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class BackupDAL
    {
        public string GetDefaultSqlBackupFolder()
        {
            const string sql = @"SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500))";
            object res = DbHelper.ExecuteScalar(sql);
            return (res == null || res == DBNull.Value) ? string.Empty : res.ToString();
        }

        public void BackupDatabase(string filePath)
        {
            string dbName = DbHelper.GetDatabaseName();
            string sql = string.Format(
                "BACKUP DATABASE [{0}] TO DISK = @FilePath WITH INIT, FORMAT, NAME = @BackupName",
                dbName.Replace("]", "]]"));

            using (SqlConnection conn = DbHelper.CreateMasterConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.CommandTimeout = 300;
                cmd.Parameters.Add("@FilePath", SqlDbType.NVarChar, 500).Value = filePath;
                cmd.Parameters.Add("@BackupName", SqlDbType.NVarChar, 200).Value = dbName + " Full Backup";
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void RestoreDatabase(string filePath)
        {
            string dbName = DbHelper.GetDatabaseName();
            string safeDb = dbName.Replace("]", "]]");

            SqlConnection.ClearAllPools();

            using (SqlConnection conn = DbHelper.CreateMasterConnection())
            {
                conn.Open();
                string sqlSingle = string.Format("ALTER DATABASE [{0}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE", safeDb);
                string sqlRestore = string.Format("RESTORE DATABASE [{0}] FROM DISK = @FilePath WITH REPLACE", safeDb);
                string sqlMulti = string.Format("ALTER DATABASE [{0}] SET MULTI_USER", safeDb);

                try
                {
                    using (SqlCommand cmdSingle = new SqlCommand(sqlSingle, conn))
                    {
                        cmdSingle.CommandTimeout = 120;
                        cmdSingle.ExecuteNonQuery();
                    }

                    using (SqlCommand cmdRestore = new SqlCommand(sqlRestore, conn))
                    {
                        cmdRestore.CommandTimeout = 300;
                        cmdRestore.Parameters.Add("@FilePath", SqlDbType.NVarChar, 500).Value = filePath;
                        cmdRestore.ExecuteNonQuery();
                    }
                }
                finally
                {
                    try
                    {
                        using (SqlCommand cmdMulti = new SqlCommand(sqlMulti, conn))
                        {
                            cmdMulti.CommandTimeout = 120;
                            cmdMulti.ExecuteNonQuery();
                        }
                    }
                    catch
                    {
                        // Best-effort restore to MULTI_USER
                    }
                }
            }
        }
    }
}
