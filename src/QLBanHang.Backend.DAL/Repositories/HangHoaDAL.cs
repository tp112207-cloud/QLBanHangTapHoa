using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class HangHoaDAL
    {
        public List<HangHoa> GetAll(bool? chiHoatDong, string keyword, int? maLoai)
        {
            const string sql = @"
                SELECT hh.MaHang, hh.MaVach, hh.TenHang, hh.MaLoai, hh.MaDVT,
                       hh.GiaNhap, hh.GiaBan, hh.SoLuongTon, hh.TonToiThieu, hh.TrangThai,
                       lh.TenLoai, dvt.TenDVT
                FROM dbo.HangHoa hh
                INNER JOIN dbo.LoaiHang lh ON hh.MaLoai = lh.MaLoai
                INNER JOIN dbo.DonViTinh dvt ON hh.MaDVT = dvt.MaDVT
                WHERE (@ChiHoatDong IS NULL OR hh.TrangThai = @ChiHoatDong)
                  AND (@MaLoai IS NULL OR hh.MaLoai = @MaLoai)
                  AND (@Keyword = '' OR hh.MaHang LIKE @Pattern OR hh.MaVach LIKE @Pattern OR hh.TenHang LIKE @Pattern)
                ORDER BY hh.TenHang ASC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            List<HangHoa> list = new List<HangHoa>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@ChiHoatDong", SqlDbType.Bit).Value = chiHoatDong.HasValue ? (object)chiHoatDong.Value : DBNull.Value;
                cmd.Parameters.Add("@MaLoai", SqlDbType.Int).Value = maLoai.HasValue ? (object)maLoai.Value : DBNull.Value;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 150).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 170).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) list.Add(MapHangHoa(r));
                }
            }
            return list;
        }

        public HangHoa GetByMaHang(string maHang)
        {
            const string sql = @"
                SELECT hh.MaHang, hh.MaVach, hh.TenHang, hh.MaLoai, hh.MaDVT,
                       hh.GiaNhap, hh.GiaBan, hh.SoLuongTon, hh.TonToiThieu, hh.TrangThai,
                       lh.TenLoai, dvt.TenDVT
                FROM dbo.HangHoa hh
                INNER JOIN dbo.LoaiHang lh ON hh.MaLoai = lh.MaLoai
                INNER JOIN dbo.DonViTinh dvt ON hh.MaDVT = dvt.MaDVT
                WHERE hh.MaHang = @MaHang";

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@MaHang", SqlDbType.VarChar, 20).Value = maHang;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read()) return MapHangHoa(r);
                }
            }
            return null;
        }

        public HangHoa GetByMaVachOrMaHang(string code)
        {
            const string sql = @"
                SELECT TOP 1 hh.MaHang, hh.MaVach, hh.TenHang, hh.MaLoai, hh.MaDVT,
                       hh.GiaNhap, hh.GiaBan, hh.SoLuongTon, hh.TonToiThieu, hh.TrangThai,
                       lh.TenLoai, dvt.TenDVT
                FROM dbo.HangHoa hh
                INNER JOIN dbo.LoaiHang lh ON hh.MaLoai = lh.MaLoai
                INNER JOIN dbo.DonViTinh dvt ON hh.MaDVT = dvt.MaDVT
                WHERE hh.TrangThai = 1 AND (hh.MaVach = @Code OR hh.MaHang = @Code)";

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = code;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read()) return MapHangHoa(r);
                }
            }
            return null;
        }

        public List<HangHoa> SearchPos(string keyword, int maxRows)
        {
            const string sql = @"
                SELECT TOP (@MaxRows) hh.MaHang, hh.MaVach, hh.TenHang, hh.MaLoai, hh.MaDVT,
                       hh.GiaNhap, hh.GiaBan, hh.SoLuongTon, hh.TonToiThieu, hh.TrangThai,
                       lh.TenLoai, dvt.TenDVT
                FROM dbo.HangHoa hh
                INNER JOIN dbo.LoaiHang lh ON hh.MaLoai = lh.MaLoai
                INNER JOIN dbo.DonViTinh dvt ON hh.MaDVT = dvt.MaDVT
                WHERE hh.TrangThai = 1
                  AND (@Keyword = '' OR hh.MaHang LIKE @Pattern OR hh.MaVach LIKE @Pattern OR hh.TenHang LIKE @Pattern)
                ORDER BY
                    CASE WHEN hh.MaVach = @Keyword OR hh.MaHang = @Keyword THEN 0 ELSE 1 END,
                    hh.TenHang ASC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            List<HangHoa> list = new List<HangHoa>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@MaxRows", SqlDbType.Int).Value = maxRows;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 150).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 170).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) list.Add(MapHangHoa(r));
                }
            }
            return list;
        }

        public bool ExistsMaHang(string maHang)
        {
            const string sql = @"SELECT COUNT(1) FROM dbo.HangHoa WHERE MaHang = @MaHang";
            object res = DbHelper.ExecuteScalar(sql, new SqlParameter("@MaHang", SqlDbType.VarChar, 20) { Value = maHang });
            return Convert.ToInt32(res) > 0;
        }

        public bool ExistsMaVach(string maVach, string excludeMaHang)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.HangHoa
                WHERE MaVach = @MaVach AND (@ExcludeMaHang = '' OR MaHang <> @ExcludeMaHang)";

            object res = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@MaVach", SqlDbType.VarChar, 50) { Value = maVach },
                new SqlParameter("@ExcludeMaHang", SqlDbType.VarChar, 20) { Value = excludeMaHang ?? string.Empty });
            return Convert.ToInt32(res) > 0;
        }

        public void Insert(HangHoa hh)
        {
            const string sql = @"
                INSERT INTO dbo.HangHoa (MaHang, MaVach, TenHang, MaLoai, MaDVT, GiaNhap, GiaBan, SoLuongTon, TonToiThieu, TrangThai)
                VALUES (@MaHang, @MaVach, @TenHang, @MaLoai, @MaDVT, @GiaNhap, @GiaBan, @SoLuongTon, @TonToiThieu, @TrangThai)";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaHang", SqlDbType.VarChar, 20) { Value = hh.MaHang },
                new SqlParameter("@MaVach", SqlDbType.VarChar, 50) { Value = DbHelper.DbNullOrValue(hh.MaVach) },
                new SqlParameter("@TenHang", SqlDbType.NVarChar, 150) { Value = hh.TenHang },
                new SqlParameter("@MaLoai", SqlDbType.Int) { Value = hh.MaLoai },
                new SqlParameter("@MaDVT", SqlDbType.Int) { Value = hh.MaDVT },
                new SqlParameter("@GiaNhap", SqlDbType.Decimal) { Value = hh.GiaNhap },
                new SqlParameter("@GiaBan", SqlDbType.Decimal) { Value = hh.GiaBan },
                new SqlParameter("@SoLuongTon", SqlDbType.Int) { Value = hh.SoLuongTon },
                new SqlParameter("@TonToiThieu", SqlDbType.Int) { Value = hh.TonToiThieu },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = hh.TrangThai });
        }

        public void Update(HangHoa hh)
        {
            const string sql = @"
                UPDATE dbo.HangHoa
                SET MaVach = @MaVach,
                    TenHang = @TenHang,
                    MaLoai = @MaLoai,
                    MaDVT = @MaDVT,
                    GiaNhap = @GiaNhap,
                    GiaBan = @GiaBan,
                    SoLuongTon = @SoLuongTon,
                    TonToiThieu = @TonToiThieu,
                    TrangThai = @TrangThai
                WHERE MaHang = @MaHang";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaHang", SqlDbType.VarChar, 20) { Value = hh.MaHang },
                new SqlParameter("@MaVach", SqlDbType.VarChar, 50) { Value = DbHelper.DbNullOrValue(hh.MaVach) },
                new SqlParameter("@TenHang", SqlDbType.NVarChar, 150) { Value = hh.TenHang },
                new SqlParameter("@MaLoai", SqlDbType.Int) { Value = hh.MaLoai },
                new SqlParameter("@MaDVT", SqlDbType.Int) { Value = hh.MaDVT },
                new SqlParameter("@GiaNhap", SqlDbType.Decimal) { Value = hh.GiaNhap },
                new SqlParameter("@GiaBan", SqlDbType.Decimal) { Value = hh.GiaBan },
                new SqlParameter("@SoLuongTon", SqlDbType.Int) { Value = hh.SoLuongTon },
                new SqlParameter("@TonToiThieu", SqlDbType.Int) { Value = hh.TonToiThieu },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = hh.TrangThai });
        }

        public void SoftDelete(string maHang)
        {
            const string sql = @"UPDATE dbo.HangHoa SET TrangThai = 0 WHERE MaHang = @MaHang";
            DbHelper.ExecuteNonQuery(sql, new SqlParameter("@MaHang", SqlDbType.VarChar, 20) { Value = maHang });
        }

        public List<HangHoa> GetHangTonThap()
        {
            const string sql = @"
                SELECT hh.MaHang, hh.MaVach, hh.TenHang, hh.MaLoai, hh.MaDVT,
                       hh.GiaNhap, hh.GiaBan, hh.SoLuongTon, hh.TonToiThieu, hh.TrangThai,
                       lh.TenLoai, dvt.TenDVT
                FROM dbo.HangHoa hh
                INNER JOIN dbo.LoaiHang lh ON hh.MaLoai = lh.MaLoai
                INNER JOIN dbo.DonViTinh dvt ON hh.MaDVT = dvt.MaDVT
                WHERE hh.TrangThai = 1 AND hh.SoLuongTon <= hh.TonToiThieu
                ORDER BY hh.SoLuongTon ASC, hh.TenHang ASC";

            List<HangHoa> list = new List<HangHoa>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) list.Add(MapHangHoa(r));
                }
            }
            return list;
        }

        public static HangHoa MapHangHoa(IDataRecord r)
        {
            return new HangHoa
            {
                MaHang = DbHelper.GetString(r, "MaHang"),
                MaVach = DbHelper.GetString(r, "MaVach"),
                TenHang = DbHelper.GetString(r, "TenHang"),
                MaLoai = DbHelper.GetInt(r, "MaLoai"),
                MaDVT = DbHelper.GetInt(r, "MaDVT"),
                GiaNhap = DbHelper.GetDecimal(r, "GiaNhap"),
                GiaBan = DbHelper.GetDecimal(r, "GiaBan"),
                SoLuongTon = DbHelper.GetInt(r, "SoLuongTon"),
                TonToiThieu = DbHelper.GetInt(r, "TonToiThieu"),
                TrangThai = DbHelper.GetBool(r, "TrangThai"),
                TenLoai = DbHelper.GetString(r, "TenLoai"),
                TenDVT = DbHelper.GetString(r, "TenDVT")
            };
        }
    }
}
