using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class KhachHangDAL
    {
        public List<KhachHang> GetAll(bool? chiHoatDong, string keyword)
        {
            const string sql = @"
                SELECT MaKH, HoTen, SoDienThoai, DiaChi, GhiChu, CongNo, TrangThai
                FROM dbo.KhachHang
                WHERE (@ChiHoatDong IS NULL OR TrangThai = @ChiHoatDong)
                  AND (@Keyword = '' OR HoTen LIKE @Pattern OR SoDienThoai LIKE @Pattern OR DiaChi LIKE @Pattern)
                ORDER BY HoTen ASC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            List<KhachHang> list = new List<KhachHang>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@ChiHoatDong", SqlDbType.Bit).Value = chiHoatDong.HasValue ? (object)chiHoatDong.Value : DBNull.Value;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 100).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 120).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) list.Add(MapKhachHang(r));
                }
            }
            return list;
        }

        public KhachHang GetById(int maKH)
        {
            const string sql = @"
                SELECT MaKH, HoTen, SoDienThoai, DiaChi, GhiChu, CongNo, TrangThai
                FROM dbo.KhachHang
                WHERE MaKH = @MaKH";

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@MaKH", SqlDbType.Int).Value = maKH;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read()) return MapKhachHang(r);
                }
            }
            return null;
        }

        public bool ExistsSoDienThoai(string sdt, int excludeMaKH)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.KhachHang
                WHERE SoDienThoai = @SoDienThoai AND MaKH <> @ExcludeMaKH";

            object res = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@SoDienThoai", SqlDbType.VarChar, 15) { Value = sdt },
                new SqlParameter("@ExcludeMaKH", SqlDbType.Int) { Value = excludeMaKH });
            return Convert.ToInt32(res) > 0;
        }

        public int Insert(KhachHang kh)
        {
            const string sql = @"
                INSERT INTO dbo.KhachHang (HoTen, SoDienThoai, DiaChi, GhiChu, CongNo, TrangThai)
                VALUES (@HoTen, @SoDienThoai, @DiaChi, @GhiChu, @CongNo, @TrangThai);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            object res = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@HoTen", SqlDbType.NVarChar, 100) { Value = kh.HoTen },
                new SqlParameter("@SoDienThoai", SqlDbType.VarChar, 15) { Value = DbHelper.DbNullOrValue(kh.SoDienThoai) },
                new SqlParameter("@DiaChi", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(kh.DiaChi) },
                new SqlParameter("@GhiChu", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(kh.GhiChu) },
                new SqlParameter("@CongNo", SqlDbType.Decimal) { Value = kh.CongNo },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = kh.TrangThai });
            return Convert.ToInt32(res);
        }

        public void Update(KhachHang kh)
        {
            const string sql = @"
                UPDATE dbo.KhachHang
                SET HoTen = @HoTen,
                    SoDienThoai = @SoDienThoai,
                    DiaChi = @DiaChi,
                    GhiChu = @GhiChu,
                    TrangThai = @TrangThai
                WHERE MaKH = @MaKH";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaKH", SqlDbType.Int) { Value = kh.MaKH },
                new SqlParameter("@HoTen", SqlDbType.NVarChar, 100) { Value = kh.HoTen },
                new SqlParameter("@SoDienThoai", SqlDbType.VarChar, 15) { Value = DbHelper.DbNullOrValue(kh.SoDienThoai) },
                new SqlParameter("@DiaChi", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(kh.DiaChi) },
                new SqlParameter("@GhiChu", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(kh.GhiChu) },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = kh.TrangThai });
        }

        public void SoftDelete(int maKH)
        {
            const string sql = @"UPDATE dbo.KhachHang SET TrangThai = 0 WHERE MaKH = @MaKH";
            DbHelper.ExecuteNonQuery(sql, new SqlParameter("@MaKH", SqlDbType.Int) { Value = maKH });
        }

        private static KhachHang MapKhachHang(IDataRecord r)
        {
            return new KhachHang
            {
                MaKH = DbHelper.GetInt(r, "MaKH"),
                HoTen = DbHelper.GetString(r, "HoTen"),
                SoDienThoai = DbHelper.GetString(r, "SoDienThoai"),
                DiaChi = DbHelper.GetString(r, "DiaChi"),
                GhiChu = DbHelper.GetString(r, "GhiChu"),
                CongNo = DbHelper.GetDecimal(r, "CongNo"),
                TrangThai = DbHelper.GetBool(r, "TrangThai")
            };
        }
    }
}
