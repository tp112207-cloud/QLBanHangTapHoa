using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class ThongKeDAL
    {
        public DashboardKpiDTO GetDashboardKpi(int hanNoNgay)
        {
            DashboardKpiDTO dto = new DashboardKpiDTO();

            const string sqlToday = @"
                SELECT ISNULL(SUM(TongThanhToan), 0) AS DoanhThuHomNay,
                       COUNT(1) AS SoHoaDonHomNay
                FROM dbo.HoaDon
                WHERE TrangThai = N'Hiệu lực'
                  AND NgayLap >= @HomNay AND NgayLap < @NgayMai";

            DateTime homNay = DateTime.Today;
            DateTime ngayMai = homNay.AddDays(1);

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sqlToday, conn))
            {
                cmd.Parameters.Add("@HomNay", SqlDbType.DateTime).Value = homNay;
                cmd.Parameters.Add("@NgayMai", SqlDbType.DateTime).Value = ngayMai;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        dto.DoanhThuHomNay = DbHelper.GetDecimal(r, "DoanhThuHomNay");
                        dto.SoHoaDonHomNay = DbHelper.GetInt(r, "SoHoaDonHomNay");
                    }
                }
            }

            HangHoaDAL hangHoaDal = new HangHoaDAL();
            dto.HangTonThap = hangHoaDal.GetHangTonThap();
            dto.SoHangTonThap = dto.HangTonThap.Count;

            CongNoThanhToanDAL congNoDal = new CongNoThanhToanDAL();
            List<CongNoDoiTuongDTO> allDebtors = congNoDal.GetCongNoKhachHang(hanNoNgay, true, string.Empty);
            foreach (CongNoDoiTuongDTO kh in allDebtors)
            {
                if (kh.QuaHan)
                {
                    dto.KhachNoQuaHan.Add(kh);
                }
            }
            dto.SoKhachNoQuaHan = dto.KhachNoQuaHan.Count;

            return dto;
        }

        public List<ThongKeDoanhThuDTO> GetThongKeDoanhThuLoiNhuan(DateTime tuNgay, DateTime denNgay, string cheDoNhom)
        {
            string sql;
            if (string.Equals(cheDoNhom, "Nam", StringComparison.OrdinalIgnoreCase))
            {
                sql = @"
                    ;WITH HD_Agg AS (
                        SELECT hd.SoHD, hd.NgayLap, hd.TongThanhToan, hd.ChietKhau,
                               ISNULL(ct.TienVon, 0) AS TienVon,
                               ISNULL(ct.LaiGopTruocCK, 0) - hd.ChietKhau AS LoiNhuanGop
                        FROM dbo.HoaDon hd
                        LEFT JOIN (
                            SELECT SoHD,
                                   SUM(CAST(SoLuong AS DECIMAL(18,0)) * GiaVon) AS TienVon,
                                   SUM(CAST(SoLuong AS DECIMAL(18,0)) * (GiaBan - GiaVon)) AS LaiGopTruocCK
                            FROM dbo.ChiTietHoaDon
                            GROUP BY SoHD
                        ) ct ON hd.SoHD = ct.SoHD
                        WHERE hd.TrangThai = N'Hiệu lực'
                          AND hd.NgayLap >= @TuNgay AND hd.NgayLap < @DenNgayExclusive
                    )
                    SELECT CAST(YEAR(NgayLap) AS VARCHAR(10)) AS NhanThoiGian,
                           COUNT(1) AS SoHoaDon,
                           ISNULL(SUM(TongThanhToan), 0) AS DoanhThu,
                           ISNULL(SUM(TienVon), 0) AS TienVon,
                           ISNULL(SUM(ChietKhau), 0) AS ChietKhau,
                           ISNULL(SUM(LoiNhuanGop), 0) AS LoiNhuanGop
                    FROM HD_Agg
                    GROUP BY YEAR(NgayLap)
                    ORDER BY YEAR(NgayLap) ASC";
            }
            else if (string.Equals(cheDoNhom, "Thang", StringComparison.OrdinalIgnoreCase))
            {
                sql = @"
                    ;WITH HD_Agg AS (
                        SELECT hd.SoHD, hd.NgayLap, hd.TongThanhToan, hd.ChietKhau,
                               ISNULL(ct.TienVon, 0) AS TienVon,
                               ISNULL(ct.LaiGopTruocCK, 0) - hd.ChietKhau AS LoiNhuanGop
                        FROM dbo.HoaDon hd
                        LEFT JOIN (
                            SELECT SoHD,
                                   SUM(CAST(SoLuong AS DECIMAL(18,0)) * GiaVon) AS TienVon,
                                   SUM(CAST(SoLuong AS DECIMAL(18,0)) * (GiaBan - GiaVon)) AS LaiGopTruocCK
                            FROM dbo.ChiTietHoaDon
                            GROUP BY SoHD
                        ) ct ON hd.SoHD = ct.SoHD
                        WHERE hd.TrangThai = N'Hiệu lực'
                          AND hd.NgayLap >= @TuNgay AND hd.NgayLap < @DenNgayExclusive
                    )
                    SELECT RIGHT('0' + CAST(MONTH(NgayLap) AS VARCHAR(2)), 2) + '/' + CAST(YEAR(NgayLap) AS VARCHAR(4)) AS NhanThoiGian,
                           COUNT(1) AS SoHoaDon,
                           ISNULL(SUM(TongThanhToan), 0) AS DoanhThu,
                           ISNULL(SUM(TienVon), 0) AS TienVon,
                           ISNULL(SUM(ChietKhau), 0) AS ChietKhau,
                           ISNULL(SUM(LoiNhuanGop), 0) AS LoiNhuanGop
                    FROM HD_Agg
                    GROUP BY YEAR(NgayLap), MONTH(NgayLap)
                    ORDER BY YEAR(NgayLap) ASC, MONTH(NgayLap) ASC";
            }
            else
            {
                sql = @"
                    ;WITH HD_Agg AS (
                        SELECT hd.SoHD, hd.NgayLap, hd.TongThanhToan, hd.ChietKhau,
                               ISNULL(ct.TienVon, 0) AS TienVon,
                               ISNULL(ct.LaiGopTruocCK, 0) - hd.ChietKhau AS LoiNhuanGop
                        FROM dbo.HoaDon hd
                        LEFT JOIN (
                            SELECT SoHD,
                                   SUM(CAST(SoLuong AS DECIMAL(18,0)) * GiaVon) AS TienVon,
                                   SUM(CAST(SoLuong AS DECIMAL(18,0)) * (GiaBan - GiaVon)) AS LaiGopTruocCK
                            FROM dbo.ChiTietHoaDon
                            GROUP BY SoHD
                        ) ct ON hd.SoHD = ct.SoHD
                        WHERE hd.TrangThai = N'Hiệu lực'
                          AND hd.NgayLap >= @TuNgay AND hd.NgayLap < @DenNgayExclusive
                    )
                    SELECT CONVERT(VARCHAR(10), CAST(NgayLap AS DATE), 103) AS NhanThoiGian,
                           COUNT(1) AS SoHoaDon,
                           ISNULL(SUM(TongThanhToan), 0) AS DoanhThu,
                           ISNULL(SUM(TienVon), 0) AS TienVon,
                           ISNULL(SUM(ChietKhau), 0) AS ChietKhau,
                           ISNULL(SUM(LoiNhuanGop), 0) AS LoiNhuanGop
                    FROM HD_Agg
                    GROUP BY CAST(NgayLap AS DATE)
                    ORDER BY CAST(NgayLap AS DATE) ASC";
            }

            List<ThongKeDoanhThuDTO> list = new List<ThongKeDoanhThuDTO>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@TuNgay", SqlDbType.DateTime).Value = tuNgay.Date;
                cmd.Parameters.Add("@DenNgayExclusive", SqlDbType.DateTime).Value = denNgay.Date.AddDays(1);
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new ThongKeDoanhThuDTO
                        {
                            NhanThoiGian = DbHelper.GetString(r, "NhanThoiGian"),
                            SoHoaDon = DbHelper.GetInt(r, "SoHoaDon"),
                            DoanhThu = DbHelper.GetDecimal(r, "DoanhThu"),
                            TienVon = DbHelper.GetDecimal(r, "TienVon"),
                            ChietKhau = DbHelper.GetDecimal(r, "ChietKhau"),
                            LoiNhuanGop = DbHelper.GetDecimal(r, "LoiNhuanGop")
                        });
                    }
                }
            }
            return list;
        }

        public List<TopBanChayDTO> GetTopHangBanChay(DateTime tuNgay, DateTime denNgay, int topN)
        {
            const string sql = @"
                SELECT TOP (@TopN) ct.MaHang, hh.TenHang, dvt.TenDVT,
                       SUM(ct.SoLuong) AS TongSoLuongBan,
                       SUM(ct.ThanhTien) AS TongDoanhThu,
                       SUM(CAST(ct.SoLuong AS DECIMAL(18,0)) * (ct.GiaBan - ct.GiaVon)) AS TongLoiNhuan
                FROM dbo.ChiTietHoaDon ct
                INNER JOIN dbo.HoaDon hd ON ct.SoHD = hd.SoHD
                INNER JOIN dbo.HangHoa hh ON ct.MaHang = hh.MaHang
                INNER JOIN dbo.DonViTinh dvt ON hh.MaDVT = dvt.MaDVT
                WHERE hd.TrangThai = N'Hiệu lực'
                  AND hd.NgayLap >= @TuNgay AND hd.NgayLap < @DenNgayExclusive
                GROUP BY ct.MaHang, hh.TenHang, dvt.TenDVT
                ORDER BY TongSoLuongBan DESC, TongDoanhThu DESC";

            List<TopBanChayDTO> list = new List<TopBanChayDTO>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@TopN", SqlDbType.Int).Value = topN;
                cmd.Parameters.Add("@TuNgay", SqlDbType.DateTime).Value = tuNgay.Date;
                cmd.Parameters.Add("@DenNgayExclusive", SqlDbType.DateTime).Value = denNgay.Date.AddDays(1);
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new TopBanChayDTO
                        {
                            MaHang = DbHelper.GetString(r, "MaHang"),
                            TenHang = DbHelper.GetString(r, "TenHang"),
                            TenDVT = DbHelper.GetString(r, "TenDVT"),
                            TongSoLuongBan = DbHelper.GetInt(r, "TongSoLuongBan"),
                            TongDoanhThu = DbHelper.GetDecimal(r, "TongDoanhThu"),
                            TongLoiNhuan = DbHelper.GetDecimal(r, "TongLoiNhuan")
                        });
                    }
                }
            }
            return list;
        }
    }
}
