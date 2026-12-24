using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class NguoiDungDAL
    {
        public NguoiDung GetByTenDangNhap(string tenDangNhap)
        {
            const string sql = @"
                SELECT MaND, TenDangNhap, MatKhauHash, Salt, HoTen, VaiTro, NgayTao, TrangThai, SoLanSai
                FROM dbo.NguoiDung
                WHERE TenDangNhap = @TenDangNhap";

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@TenDangNhap", SqlDbType.VarChar, 50).Value = tenDangNhap;
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read()) return MapNguoiDung(reader);
                }
            }
            return null;
        }

        public NguoiDung GetById(int maND)
        {
            const string sql = @"
                SELECT MaND, TenDangNhap, MatKhauHash, Salt, HoTen, VaiTro, NgayTao, TrangThai, SoLanSai
                FROM dbo.NguoiDung
                WHERE MaND = @MaND";

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@MaND", SqlDbType.Int).Value = maND;
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read()) return MapNguoiDung(reader);
                }
            }
            return null;
        }

        public List<NguoiDung> GetAll(string keyword)
        {
            const string sql = @"
                SELECT MaND, TenDangNhap, MatKhauHash, Salt, HoTen, VaiTro, NgayTao, TrangThai, SoLanSai
                FROM dbo.NguoiDung
                WHERE (@Keyword = '' OR TenDangNhap LIKE @Pattern OR HoTen LIKE @Pattern)
                ORDER BY MaND ASC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            List<NguoiDung> list = new List<NguoiDung>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 100).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 120).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(MapNguoiDung(reader));
                    }
                }
            }
            return list;
        }

        public bool ExistsTenDangNhap(string tenDangNhap, int excludeMaND)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.NguoiDung
                WHERE TenDangNhap = @TenDangNhap AND MaND <> @ExcludeMaND";

            object res = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@TenDangNhap", SqlDbType.VarChar, 50) { Value = tenDangNhap },
                new SqlParameter("@ExcludeMaND", SqlDbType.Int) { Value = excludeMaND });
            return Convert.ToInt32(res) > 0;
        }

        public int Insert(NguoiDung nd)
        {
            const string sql = @"
                INSERT INTO dbo.NguoiDung (TenDangNhap, MatKhauHash, Salt, HoTen, VaiTro, NgayTao, TrangThai, SoLanSai)
                VALUES (@TenDangNhap, @MatKhauHash, @Salt, @HoTen, @VaiTro, GETDATE(), @TrangThai, 0);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            object res = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@TenDangNhap", SqlDbType.VarChar, 50) { Value = nd.TenDangNhap },
                new SqlParameter("@MatKhauHash", SqlDbType.VarChar, 64) { Value = nd.MatKhauHash },
                new SqlParameter("@Salt", SqlDbType.VarChar, 64) { Value = nd.Salt },
                new SqlParameter("@HoTen", SqlDbType.NVarChar, 100) { Value = nd.HoTen },
                new SqlParameter("@VaiTro", SqlDbType.NVarChar, 20) { Value = nd.VaiTro },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = nd.TrangThai });
            return Convert.ToInt32(res);
        }

        public void Update(NguoiDung nd)
        {
            const string sql = @"
                UPDATE dbo.NguoiDung
                SET HoTen = @HoTen,
                    VaiTro = @VaiTro,
                    TrangThai = @TrangThai
                WHERE MaND = @MaND";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaND", SqlDbType.Int) { Value = nd.MaND },
                new SqlParameter("@HoTen", SqlDbType.NVarChar, 100) { Value = nd.HoTen },
                new SqlParameter("@VaiTro", SqlDbType.NVarChar, 20) { Value = nd.VaiTro },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = nd.TrangThai });
        }

        public void UpdatePassword(int maND, string hash, string salt)
        {
            const string sql = @"
                UPDATE dbo.NguoiDung
                SET MatKhauHash = @Hash,
                    Salt = @Salt,
                    SoLanSai = 0
                WHERE MaND = @MaND";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaND", SqlDbType.Int) { Value = maND },
                new SqlParameter("@Hash", SqlDbType.VarChar, 64) { Value = hash },
                new SqlParameter("@Salt", SqlDbType.VarChar, 64) { Value = salt });
        }

        public void UpdateTrangThai(int maND, bool trangThai)
        {
            const string sql = @"
                UPDATE dbo.NguoiDung
                SET TrangThai = @TrangThai,
                    SoLanSai = CASE WHEN @TrangThai = 1 THEN 0 ELSE SoLanSai END
                WHERE MaND = @MaND";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaND", SqlDbType.Int) { Value = maND },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = trangThai });
        }

        public void UpdateLoginFailCount(int maND, int soLanSai, bool trangThai)
        {
            const string sql = @"
                UPDATE dbo.NguoiDung
                SET SoLanSai = @SoLanSai,
                    TrangThai = @TrangThai
                WHERE MaND = @MaND";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaND", SqlDbType.Int) { Value = maND },
                new SqlParameter("@SoLanSai", SqlDbType.Int) { Value = soLanSai },
                new SqlParameter("@TrangThai", SqlDbType.Bit) { Value = trangThai });
        }

        public void ResetLoginFailCount(int maND)
        {
            const string sql = @"UPDATE dbo.NguoiDung SET SoLanSai = 0 WHERE MaND = @MaND";
            DbHelper.ExecuteNonQuery(sql, new SqlParameter("@MaND", SqlDbType.Int) { Value = maND });
        }

        public void InsertLichSuDangNhap(LichSuDangNhap ls)
        {
            const string sql = @"
                INSERT INTO dbo.LichSuDangNhap (MaND, DiaChiIP, TenThietBi, ThoiGian)
                VALUES (@MaND, @DiaChiIP, @TenThietBi, GETDATE())";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaND", SqlDbType.Int) { Value = ls.MaND },
                new SqlParameter("@DiaChiIP", SqlDbType.VarChar, 45) { Value = DbHelper.DbNullOrValue(ls.DiaChiIP) },
                new SqlParameter("@TenThietBi", SqlDbType.NVarChar, 100) { Value = DbHelper.DbNullOrValue(ls.TenThietBi) });
        }

        public List<LichSuDangNhapViewDTO> GetLichSuDangNhap(DateTime tuNgay, DateTime denNgay, int? maND)
        {
            const string sql = @"
                SELECT ls.MaLS, ls.MaND, nd.TenDangNhap, nd.HoTen, nd.VaiTro, ls.DiaChiIP, ls.TenThietBi, ls.ThoiGian
                FROM dbo.LichSuDangNhap ls
                INNER JOIN dbo.NguoiDung nd ON ls.MaND = nd.MaND
                WHERE ls.ThoiGian >= @TuNgay AND ls.ThoiGian < @DenNgayExclusive
                  AND (@MaND IS NULL OR ls.MaND = @MaND)
                ORDER BY ls.ThoiGian DESC, ls.MaLS DESC";

            List<LichSuDangNhapViewDTO> list = new List<LichSuDangNhapViewDTO>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@TuNgay", SqlDbType.DateTime).Value = tuNgay.Date;
                cmd.Parameters.Add("@DenNgayExclusive", SqlDbType.DateTime).Value = denNgay.Date.AddDays(1);
                cmd.Parameters.Add("@MaND", SqlDbType.Int).Value = maND.HasValue ? (object)maND.Value : DBNull.Value;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new LichSuDangNhapViewDTO
                        {
                            MaLS = DbHelper.GetLong(r, "MaLS"),
                            MaND = DbHelper.GetInt(r, "MaND"),
                            TenDangNhap = DbHelper.GetString(r, "TenDangNhap"),
                            HoTen = DbHelper.GetString(r, "HoTen"),
                            VaiTro = DbHelper.GetString(r, "VaiTro"),
                            DiaChiIP = DbHelper.GetString(r, "DiaChiIP"),
                            TenThietBi = DbHelper.GetString(r, "TenThietBi"),
                            ThoiGian = DbHelper.GetDateTime(r, "ThoiGian")
                        });
                    }
                }
            }
            return list;
        }

        private static NguoiDung MapNguoiDung(IDataRecord r)
        {
            return new NguoiDung
            {
                MaND = DbHelper.GetInt(r, "MaND"),
                TenDangNhap = DbHelper.GetString(r, "TenDangNhap"),
                MatKhauHash = DbHelper.GetString(r, "MatKhauHash"),
                Salt = DbHelper.GetString(r, "Salt"),
                HoTen = DbHelper.GetString(r, "HoTen"),
                VaiTro = DbHelper.GetString(r, "VaiTro"),
                NgayTao = DbHelper.GetDateTime(r, "NgayTao"),
                TrangThai = DbHelper.GetBool(r, "TrangThai"),
                SoLanSai = DbHelper.GetInt(r, "SoLanSai")
            };
        }
    }
}
