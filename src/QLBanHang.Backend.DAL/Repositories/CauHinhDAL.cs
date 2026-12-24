using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class CauHinhDAL
    {
        public List<CauHinhHeThong> GetAll()
        {
            const string sql = @"
                SELECT KhoaCauHinh, GiaTri, MoTa
                FROM dbo.CauHinhHeThong
                ORDER BY KhoaCauHinh ASC";

            List<CauHinhHeThong> list = new List<CauHinhHeThong>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new CauHinhHeThong
                        {
                            KhoaCauHinh = DbHelper.GetString(r, "KhoaCauHinh"),
                            GiaTri = DbHelper.GetString(r, "GiaTri"),
                            MoTa = DbHelper.GetString(r, "MoTa")
                        });
                    }
                }
            }
            return list;
        }

        public string GetGiaTri(string khoa, string defaultValue)
        {
            const string sql = @"SELECT GiaTri FROM dbo.CauHinhHeThong WHERE KhoaCauHinh = @Khoa";
            object res = DbHelper.ExecuteScalar(sql, new SqlParameter("@Khoa", SqlDbType.VarChar, 50) { Value = khoa });
            if (res == null || res == System.DBNull.Value) return defaultValue;
            return res.ToString();
        }

        public void SaveCauHinh(List<CauHinhHeThong> configs)
        {
            using (SqlConnection conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    try
                    {
                        const string sqlUpsert = @"
                            IF EXISTS (SELECT 1 FROM dbo.CauHinhHeThong WHERE KhoaCauHinh = @Khoa)
                                UPDATE dbo.CauHinhHeThong SET GiaTri = @GiaTri WHERE KhoaCauHinh = @Khoa;
                            ELSE
                                INSERT INTO dbo.CauHinhHeThong (KhoaCauHinh, GiaTri, MoTa) VALUES (@Khoa, @GiaTri, @MoTa);";

                        foreach (CauHinhHeThong cfg in configs)
                        {
                            using (SqlCommand cmd = new SqlCommand(sqlUpsert, conn, tran))
                            {
                                cmd.Parameters.Add("@Khoa", SqlDbType.VarChar, 50).Value = cfg.KhoaCauHinh;
                                cmd.Parameters.Add("@GiaTri", SqlDbType.NVarChar, 255).Value = cfg.GiaTri ?? string.Empty;
                                cmd.Parameters.Add("@MoTa", SqlDbType.NVarChar, 255).Value = DbHelper.DbNullOrValue(cfg.MoTa);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        tran.Commit();
                    }
                    catch
                    {
                        try { tran.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }
    }
}
