using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class LoaiHangDAL
    {
        public List<LoaiHang> GetAll(bool? chiHoatDong, string keyword)
        {
            const string sql = @"
                SELECT MaLoai, TenLoai, MoTa, TrangThai
                FROM dbo.LoaiHang
                WHERE (@ChiHoatDong IS NULL OR TrangThai = @ChiHoatDong)
                  AND (@Keyword = '' OR TenLoai LIKE @Pattern OR MoTa LIKE @Pattern)
                ORDER BY TenLoai ASC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            List<LoaiHang> list = new List<LoaiHang>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@ChiHoatDong", SqlDbType.Bit).Value = chiHoatDong.HasValue ? (object)chiHoatDong.Value : DBNull.Value;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 100).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 120).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new LoaiHang
                        {
                            MaLoai = DbHelper.GetInt(r, "MaLoai"),
                            TenLoai = DbHelper.GetString(r, "TenLoai"),
                            MoTa = DbHelper.GetString(r, "MoTa"),
                            TrangThai = DbHelper.GetBool(r, "TrangThai")
                        });
                    }
                }
            }
            return list;
        }

        public bool ExistsTenLoai(string tenLoai, int excludeMaLoai)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.LoaiHang
                WHERE TenLoai = @TenLoai AND MaLoai <> @ExcludeMaLoai";

            object res = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@TenLoai", SqlDbType.NVarChar, 100) { Value = tenLoai },
                new SqlParameter("@ExcludeMaLoai", SqlDbType.Int) { Value = excludeMaLoai });
            return Convert.ToInt32(res) > 0;
        }

        public int Insert(LoaiHang lh)
        {
            const string sql = @"
                INSERT INTO dbo.LoaiHang (TenLoai, MoTa, TrangThai)
                VALUES (@TenLoai, @MoTa, @TrangThai);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            object res = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@TenLoai", SqlDbType.NVarChar, 100) { Value = lh.TenLoai },
                new SqlParameter("@MoTa", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(lh.MoTa) },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = lh.TrangThai });
            return Convert.ToInt32(res);
        }

        public void Update(LoaiHang lh)
        {
            const string sql = @"
                UPDATE dbo.LoaiHang
                SET TenLoai = @TenLoai,
                    MoTa = @MoTa,
                    TrangThai = @TrangThai
                WHERE MaLoai = @MaLoai";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaLoai", SqlDbType.Int) { Value = lh.MaLoai },
                new SqlParameter("@TenLoai", SqlDbType.NVarChar, 100) { Value = lh.TenLoai },
                new SqlParameter("@MoTa", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(lh.MoTa) },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = lh.TrangThai });
        }

        public void SoftDelete(int maLoai)
        {
            const string sql = @"UPDATE dbo.LoaiHang SET TrangThai = 0 WHERE MaLoai = @MaLoai";
            DbHelper.ExecuteNonQuery(sql, new SqlParameter("@MaLoai", SqlDbType.Int) { Value = maLoai });
        }
    }
}
