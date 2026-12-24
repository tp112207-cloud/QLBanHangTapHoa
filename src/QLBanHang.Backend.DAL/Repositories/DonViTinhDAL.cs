using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class DonViTinhDAL
    {
        public List<DonViTinh> GetAll(bool? chiHoatDong, string keyword)
        {
            const string sql = @"
                SELECT MaDVT, TenDVT, TrangThai
                FROM dbo.DonViTinh
                WHERE (@ChiHoatDong IS NULL OR TrangThai = @ChiHoatDong)
                  AND (@Keyword = '' OR TenDVT LIKE @Pattern)
                ORDER BY TenDVT ASC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            List<DonViTinh> list = new List<DonViTinh>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@ChiHoatDong", SqlDbType.Bit).Value = chiHoatDong.HasValue ? (object)chiHoatDong.Value : DBNull.Value;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 50).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 70).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new DonViTinh
                        {
                            MaDVT = DbHelper.GetInt(r, "MaDVT"),
                            TenDVT = DbHelper.GetString(r, "TenDVT"),
                            TrangThai = DbHelper.GetBool(r, "TrangThai")
                        });
                    }
                }
            }
            return list;
        }

        public bool ExistsTenDVT(string tenDVT, int excludeMaDVT)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.DonViTinh
                WHERE TenDVT = @TenDVT AND MaDVT <> @ExcludeMaDVT";

            object res = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@TenDVT", SqlDbType.NVarChar, 50) { Value = tenDVT },
                new SqlParameter("@ExcludeMaDVT", SqlDbType.Int) { Value = excludeMaDVT });
            return Convert.ToInt32(res) > 0;
        }

        public int Insert(DonViTinh dvt)
        {
            const string sql = @"
                INSERT INTO dbo.DonViTinh (TenDVT, TrangThai)
                VALUES (@TenDVT, @TrangThai);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            object res = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@TenDVT", SqlDbType.NVarChar, 50) { Value = dvt.TenDVT },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = dvt.TrangThai });
            return Convert.ToInt32(res);
        }

        public void Update(DonViTinh dvt)
        {
            const string sql = @"
                UPDATE dbo.DonViTinh
                SET TenDVT = @TenDVT,
                    TrangThai = @TrangThai
                WHERE MaDVT = @MaDVT";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaDVT", SqlDbType.Int) { Value = dvt.MaDVT },
                new SqlParameter("@TenDVT", SqlDbType.NVarChar, 50) { Value = dvt.TenDVT },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = dvt.TrangThai });
        }

        public void SoftDelete(int maDVT)
        {
            const string sql = @"UPDATE dbo.DonViTinh SET TrangThai = 0 WHERE MaDVT = @MaDVT";
            DbHelper.ExecuteNonQuery(sql, new SqlParameter("@MaDVT", SqlDbType.Int) { Value = maDVT });
        }
    }
}
