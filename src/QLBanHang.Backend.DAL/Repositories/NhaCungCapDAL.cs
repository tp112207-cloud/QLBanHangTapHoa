using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class NhaCungCapDAL
    {
        public List<NhaCungCap> GetAll(bool? chiHoatDong, string keyword)
        {
            const string sql = @"
                SELECT MaNCC, TenNCC, SoDienThoai, DiaChi, GhiChu, CongNo, TrangThai
                FROM dbo.NhaCungCap
                WHERE (@ChiHoatDong IS NULL OR TrangThai = @ChiHoatDong)
                  AND (@Keyword = '' OR TenNCC LIKE @Pattern OR SoDienThoai LIKE @Pattern OR DiaChi LIKE @Pattern)
                ORDER BY TenNCC ASC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            List<NhaCungCap> list = new List<NhaCungCap>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@ChiHoatDong", SqlDbType.Bit).Value = chiHoatDong.HasValue ? (object)chiHoatDong.Value : DBNull.Value;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 150).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 170).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) list.Add(MapNhaCungCap(r));
                }
            }
            return list;
        }

        public NhaCungCap GetById(int maNCC)
        {
            const string sql = @"
                SELECT MaNCC, TenNCC, SoDienThoai, DiaChi, GhiChu, CongNo, TrangThai
                FROM dbo.NhaCungCap
                WHERE MaNCC = @MaNCC";

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@MaNCC", SqlDbType.Int).Value = maNCC;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read()) return MapNhaCungCap(r);
                }
            }
            return null;
        }

        public int Insert(NhaCungCap ncc)
        {
            const string sql = @"
                INSERT INTO dbo.NhaCungCap (TenNCC, SoDienThoai, DiaChi, GhiChu, CongNo, TrangThai)
                VALUES (@TenNCC, @SoDienThoai, @DiaChi, @GhiChu, @CongNo, @TrangThai);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            object res = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@TenNCC", SqlDbType.NVarChar, 150) { Value = ncc.TenNCC },
                new SqlParameter("@SoDienThoai", SqlDbType.VarChar, 15) { Value = DbHelper.DbNullOrValue(ncc.SoDienThoai) },
                new SqlParameter("@DiaChi", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(ncc.DiaChi) },
                new SqlParameter("@GhiChu", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(ncc.GhiChu) },
                new SqlParameter("@CongNo", SqlDbType.Decimal) { Value = ncc.CongNo },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = ncc.TrangThai });
            return Convert.ToInt32(res);
        }

        public void Update(NhaCungCap ncc)
        {
            const string sql = @"
                UPDATE dbo.NhaCungCap
                SET TenNCC = @TenNCC,
                    SoDienThoai = @SoDienThoai,
                    DiaChi = @DiaChi,
                    GhiChu = @GhiChu,
                    TrangThai = @TrangThai
                WHERE MaNCC = @MaNCC";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaNCC", SqlDbType.Int) { Value = ncc.MaNCC },
                new SqlParameter("@TenNCC", SqlDbType.NVarChar, 150) { Value = ncc.TenNCC },
                new SqlParameter("@SoDienThoai", SqlDbType.VarChar, 15) { Value = DbHelper.DbNullOrValue(ncc.SoDienThoai) },
                new SqlParameter("@DiaChi", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(ncc.DiaChi) },
                new SqlParameter("@GhiChu", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(ncc.GhiChu) },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = ncc.TrangThai });
        }

        public void SoftDelete(int maNCC)
        {
            const string sql = @"UPDATE dbo.NhaCungCap SET TrangThai = 0 WHERE MaNCC = @MaNCC";
            DbHelper.ExecuteNonQuery(sql, new SqlParameter("@MaNCC", SqlDbType.Int) { Value = maNCC });
        }

        private static NhaCungCap MapNhaCungCap(IDataRecord r)
        {
            return new NhaCungCap
            {
                MaNCC = DbHelper.GetInt(r, "MaNCC"),
                TenNCC = DbHelper.GetString(r, "TenNCC"),
                SoDienThoai = DbHelper.GetString(r, "SoDienThoai"),
                DiaChi = DbHelper.GetString(r, "DiaChi"),
                GhiChu = DbHelper.GetString(r, "GhiChu"),
                CongNo = DbHelper.GetDecimal(r, "CongNo"),
                TrangThai = DbHelper.GetBool(r, "TrangThai")
            };
        }
    }
}
