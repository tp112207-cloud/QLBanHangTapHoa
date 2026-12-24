using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class HoaDonDAL
    {
        public string TaoHoaDonTransaction(HoaDon hd, List<ChiTietHoaDon> chiTiets)
        {
            using (SqlConnection conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string prefix = "HD" + DateTime.Now.ToString("yyyyMMdd");
                        const string sqlNextCode = @"
                            SELECT ISNULL(MAX(CAST(RIGHT(SoHD, 4) AS INT)), 0)
                            FROM dbo.HoaDon WITH (UPDLOCK, HOLDLOCK)
                            WHERE SoHD LIKE @PrefixPattern AND LEN(SoHD) = 14";

                        int maxSeq = 0;
                        using (SqlCommand cmdCode = new SqlCommand(sqlNextCode, conn, tran))
                        {
                            cmdCode.Parameters.Add("@PrefixPattern", SqlDbType.VarChar, 20).Value = prefix + "%";
                            object scalar = cmdCode.ExecuteScalar();
                            if (scalar != null && scalar != DBNull.Value)
                                maxSeq = Convert.ToInt32(scalar);
                        }
                        string soHD = prefix + (maxSeq + 1).ToString("D4");
                        hd.SoHD = soHD;

                        const string sqlCheckStock = @"
                            SELECT TenHang, SoLuongTon, GiaNhap, TrangThai
                            FROM dbo.HangHoa WITH (UPDLOCK, ROWLOCK)
                            WHERE MaHang = @MaHang";

                        decimal tongTienHang = 0m;
                        foreach (ChiTietHoaDon ct in chiTiets)
                        {
                            using (SqlCommand cmdStock = new SqlCommand(sqlCheckStock, conn, tran))
                            {
                                cmdStock.Parameters.Add("@MaHang", SqlDbType.VarChar, 20).Value = ct.MaHang;
                                using (SqlDataReader r = cmdStock.ExecuteReader())
                                {
                                    if (!r.Read())
                                    {
                                        throw new InvalidOperationException("Không tìm thấy hàng hóa có mã: " + ct.MaHang);
                                    }
                                    string tenHang = DbHelper.GetString(r, "TenHang");
                                    int ton = DbHelper.GetInt(r, "SoLuongTon");
                                    decimal giaVon = DbHelper.GetDecimal(r, "GiaNhap");
                                    bool active = DbHelper.GetBool(r, "TrangThai");

                                    if (!active)
                                    {
                                        throw new InvalidOperationException("Mặt hàng '" + tenHang + "' đã ngừng kinh doanh.");
                                    }
                                    if (ton < ct.SoLuong)
                                    {
                                        throw new InvalidOperationException(
                                            string.Format("Mặt hàng '{0}' chỉ còn tồn {1}, không đủ để bán {2}.", tenHang, ton, ct.SoLuong));
                                    }
                                    ct.GiaVon = giaVon;
                                }
                            }
                            ct.SoHD = soHD;
                            ct.ThanhTien = ct.SoLuong * ct.GiaBan;
                            tongTienHang += ct.ThanhTien;
                        }

                        hd.TongTienHang = tongTienHang;
                        if (hd.ChietKhau > hd.TongTienHang)
                        {
                            throw new InvalidOperationException("Chiết khấu không được lớn hơn tổng tiền hàng.");
                        }
                        hd.TongThanhToan = hd.TongTienHang - hd.ChietKhau;
                        if (hd.SoTienDaTra < hd.TongThanhToan && !hd.MaKH.HasValue)
                        {
                            throw new InvalidOperationException("Khách lẻ không được ghi nợ. Vui lòng chọn khách hàng hoặc thanh toán đủ.");
                        }

                        const string sqlInsertHd = @"
                            INSERT INTO dbo.HoaDon
                                (SoHD, NgayLap, MaND, MaKH, TongTienHang, ChietKhau, TongThanhToan, SoTienDaTra, TrangThai, GhiChu)
                            VALUES
                                (@SoHD, GETDATE(), @MaND, @MaKH, @TongTienHang, @ChietKhau, @TongThanhToan, @SoTienDaTra, N'Hiệu lực', @GhiChu)";

                        using (SqlCommand cmdHd = new SqlCommand(sqlInsertHd, conn, tran))
                        {
                            cmdHd.Parameters.Add("@SoHD", SqlDbType.VarChar, 20).Value = hd.SoHD;
                            cmdHd.Parameters.Add("@MaND", SqlDbType.Int).Value = hd.MaND;
                            cmdHd.Parameters.Add("@MaKH", SqlDbType.Int).Value = hd.MaKH.HasValue ? (object)hd.MaKH.Value : DBNull.Value;
                            cmdHd.Parameters.Add("@TongTienHang", SqlDbType.Decimal).Value = hd.TongTienHang;
                            cmdHd.Parameters.Add("@ChietKhau", SqlDbType.Decimal).Value = hd.ChietKhau;
                            cmdHd.Parameters.Add("@TongThanhToan", SqlDbType.Decimal).Value = hd.TongThanhToan;
                            cmdHd.Parameters.Add("@SoTienDaTra", SqlDbType.Decimal).Value = hd.SoTienDaTra;
                            cmdHd.Parameters.Add("@GhiChu", SqlDbType.NVarChar, 255).Value = DbHelper.DbNullOrValue(hd.GhiChu);
                            cmdHd.ExecuteNonQuery();
                        }

                        const string sqlInsertCt = @"
                            INSERT INTO dbo.ChiTietHoaDon (SoHD, MaHang, SoLuong, GiaBan, GiaVon)
                            VALUES (@SoHD, @MaHang, @SoLuong, @GiaBan, @GiaVon)";

                        const string sqlDeductStock = @"
                            UPDATE dbo.HangHoa
                            SET SoLuongTon = SoLuongTon - @SoLuong
                            WHERE MaHang = @MaHang";

                        foreach (ChiTietHoaDon ct in chiTiets)
                        {
                            using (SqlCommand cmdCt = new SqlCommand(sqlInsertCt, conn, tran))
                            {
                                cmdCt.Parameters.Add("@SoHD", SqlDbType.VarChar, 20).Value = ct.SoHD;
                                cmdCt.Parameters.Add("@MaHang", SqlDbType.VarChar, 20).Value = ct.MaHang;
                                cmdCt.Parameters.Add("@SoLuong", SqlDbType.Int).Value = ct.SoLuong;
                                cmdCt.Parameters.Add("@GiaBan", SqlDbType.Decimal).Value = ct.GiaBan;
                                cmdCt.Parameters.Add("@GiaVon", SqlDbType.Decimal).Value = ct.GiaVon;
                                cmdCt.ExecuteNonQuery();
                            }

                            using (SqlCommand cmdUpd = new SqlCommand(sqlDeductStock, conn, tran))
                            {
                                cmdUpd.Parameters.Add("@SoLuong", SqlDbType.Int).Value = ct.SoLuong;
                                cmdUpd.Parameters.Add("@MaHang", SqlDbType.VarChar, 20).Value = ct.MaHang;
                                cmdUpd.ExecuteNonQuery();
                            }
                        }

                        decimal ghiNo = hd.TongThanhToan - hd.SoTienDaTra;
                        if (hd.MaKH.HasValue && ghiNo > 0m)
                        {
                            const string sqlAddDebt = @"
                                UPDATE dbo.KhachHang
                                SET CongNo = CongNo + @GhiNo
                                WHERE MaKH = @MaKH";

                            using (SqlCommand cmdDebt = new SqlCommand(sqlAddDebt, conn, tran))
                            {
                                cmdDebt.Parameters.Add("@GhiNo", SqlDbType.Decimal).Value = ghiNo;
                                cmdDebt.Parameters.Add("@MaKH", SqlDbType.Int).Value = hd.MaKH.Value;
                                cmdDebt.ExecuteNonQuery();
                            }
                        }

                        if (hd.SoTienDaTra > 0m)
                        {
                            const string sqlPay = @"
                                INSERT INTO dbo.LichSuThanhToan
                                    (MaPhieuLienQuan, LoaiDoiTuong, MaKH, MaNCC, MaND, SoTien, LoaiGiaoDich, GhiChu, ThoiGian)
                                VALUES
                                    (@MaPhieuLienQuan, @LoaiDoiTuong, @MaKH, NULL, @MaND, @SoTien, N'Thu', @GhiChu, GETDATE())";

                            using (SqlCommand cmdPay = new SqlCommand(sqlPay, conn, tran))
                            {
                                cmdPay.Parameters.Add("@MaPhieuLienQuan", SqlDbType.VarChar, 20).Value = hd.SoHD;
                                cmdPay.Parameters.Add("@LoaiDoiTuong", SqlDbType.NVarChar, 20).Value = hd.MaKH.HasValue ? "KhachHang" : "Khac";
                                cmdPay.Parameters.Add("@MaKH", SqlDbType.Int).Value = hd.MaKH.HasValue ? (object)hd.MaKH.Value : DBNull.Value;
                                cmdPay.Parameters.Add("@MaND", SqlDbType.Int).Value = hd.MaND;
                                cmdPay.Parameters.Add("@SoTien", SqlDbType.Decimal).Value = hd.SoTienDaTra;
                                cmdPay.Parameters.Add("@GhiChu", SqlDbType.NVarChar, 255).Value = "Thu tiền bán hàng hóa đơn " + hd.SoHD;
                                cmdPay.ExecuteNonQuery();
                            }
                        }

                        tran.Commit();
                        return soHD;
                    }
                    catch
                    {
                        try { tran.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public void HuyHoaDonTransaction(string soHD, int maND)
        {
            using (SqlConnection conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        const string sqlGetHd = @"
                            SELECT SoHD, MaKH, TongThanhToan, SoTienDaTra, TrangThai
                            FROM dbo.HoaDon WITH (UPDLOCK, ROWLOCK)
                            WHERE SoHD = @SoHD";

                        int? maKH = null;
                        decimal tongThanhToan = 0m;
                        decimal soTienDaTra = 0m;
                        string trangThai = null;

                        using (SqlCommand cmdHd = new SqlCommand(sqlGetHd, conn, tran))
                        {
                            cmdHd.Parameters.Add("@SoHD", SqlDbType.VarChar, 20).Value = soHD;
                            using (SqlDataReader r = cmdHd.ExecuteReader())
                            {
                                if (!r.Read())
                                {
                                    throw new InvalidOperationException("Không tìm thấy hóa đơn: " + soHD);
                                }
                                maKH = DbHelper.GetNullableInt(r, "MaKH");
                                tongThanhToan = DbHelper.GetDecimal(r, "TongThanhToan");
                                soTienDaTra = DbHelper.GetDecimal(r, "SoTienDaTra");
                                trangThai = DbHelper.GetString(r, "TrangThai");
                            }
                        }

                        if (!string.Equals(trangThai, "Hiệu lực", StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException("Hóa đơn " + soHD + " đã ở trạng thái '" + trangThai + "', không thể hủy.");
                        }

                        List<ChiTietHoaDon> items = new List<ChiTietHoaDon>();
                        const string sqlGetItems = @"
                            SELECT MaHang, SoLuong
                            FROM dbo.ChiTietHoaDon
                            WHERE SoHD = @SoHD";

                        using (SqlCommand cmdItems = new SqlCommand(sqlGetItems, conn, tran))
                        {
                            cmdItems.Parameters.Add("@SoHD", SqlDbType.VarChar, 20).Value = soHD;
                            using (SqlDataReader r = cmdItems.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    items.Add(new ChiTietHoaDon
                                    {
                                        MaHang = DbHelper.GetString(r, "MaHang"),
                                        SoLuong = DbHelper.GetInt(r, "SoLuong")
                                    });
                                }
                            }
                        }

                        const string sqlRestoreStock = @"
                            UPDATE dbo.HangHoa
                            SET SoLuongTon = SoLuongTon + @SoLuong
                            WHERE MaHang = @MaHang";

                        foreach (ChiTietHoaDon item in items)
                        {
                            using (SqlCommand cmdRest = new SqlCommand(sqlRestoreStock, conn, tran))
                            {
                                cmdRest.Parameters.Add("@SoLuong", SqlDbType.Int).Value = item.SoLuong;
                                cmdRest.Parameters.Add("@MaHang", SqlDbType.VarChar, 20).Value = item.MaHang;
                                cmdRest.ExecuteNonQuery();
                            }
                        }

                        decimal noConLai = tongThanhToan - soTienDaTra;
                        if (maKH.HasValue && noConLai > 0m)
                        {
                            const string sqlRevertDebt = @"
                                UPDATE dbo.KhachHang
                                SET CongNo = CASE WHEN CongNo >= @NoConLai THEN CongNo - @NoConLai ELSE 0 END
                                WHERE MaKH = @MaKH";

                            using (SqlCommand cmdDebt = new SqlCommand(sqlRevertDebt, conn, tran))
                            {
                                cmdDebt.Parameters.Add("@NoConLai", SqlDbType.Decimal).Value = noConLai;
                                cmdDebt.Parameters.Add("@MaKH", SqlDbType.Int).Value = maKH.Value;
                                cmdDebt.ExecuteNonQuery();
                            }
                        }

                        if (soTienDaTra > 0m)
                        {
                            const string sqlRefund = @"
                                INSERT INTO dbo.LichSuThanhToan
                                    (MaPhieuLienQuan, LoaiDoiTuong, MaKH, MaNCC, MaND, SoTien, LoaiGiaoDich, GhiChu, ThoiGian)
                                VALUES
                                    (@MaPhieuLienQuan, @LoaiDoiTuong, @MaKH, NULL, @MaND, @SoTien, N'Chi', @GhiChu, GETDATE())";

                            using (SqlCommand cmdRef = new SqlCommand(sqlRefund, conn, tran))
                            {
                                cmdRef.Parameters.Add("@MaPhieuLienQuan", SqlDbType.VarChar, 20).Value = soHD;
                                cmdRef.Parameters.Add("@LoaiDoiTuong", SqlDbType.NVarChar, 20).Value = maKH.HasValue ? "KhachHang" : "Khac";
                                cmdRef.Parameters.Add("@MaKH", SqlDbType.Int).Value = maKH.HasValue ? (object)maKH.Value : DBNull.Value;
                                cmdRef.Parameters.Add("@MaND", SqlDbType.Int).Value = maND;
                                cmdRef.Parameters.Add("@SoTien", SqlDbType.Decimal).Value = soTienDaTra;
                                cmdRef.Parameters.Add("@GhiChu", SqlDbType.NVarChar, 255).Value = "Hoàn tiền do hủy hóa đơn " + soHD;
                                cmdRef.ExecuteNonQuery();
                            }
                        }

                        const string sqlCancelHd = @"
                            UPDATE dbo.HoaDon
                            SET TrangThai = N'Đã hủy'
                            WHERE SoHD = @SoHD";

                        using (SqlCommand cmdCancel = new SqlCommand(sqlCancelHd, conn, tran))
                        {
                            cmdCancel.Parameters.Add("@SoHD", SqlDbType.VarChar, 20).Value = soHD;
                            cmdCancel.ExecuteNonQuery();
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

        public List<HoaDonSummaryDTO> GetHoaDonList(DateTime tuNgay, DateTime denNgay, int? maKH, int? maND, string trangThai, string keyword)
        {
            const string sql = @"
                SELECT hd.SoHD, hd.NgayLap, hd.MaND, nd.HoTen AS TenNguoiLap,
                       hd.MaKH, ISNULL(kh.HoTen, N'Khách lẻ') AS TenKhachHang, kh.SoDienThoai AS SDTKhachHang,
                       hd.TongTienHang, hd.ChietKhau, hd.TongThanhToan, hd.SoTienDaTra, hd.TrangThai, hd.GhiChu
                FROM dbo.HoaDon hd
                INNER JOIN dbo.NguoiDung nd ON hd.MaND = nd.MaND
                LEFT JOIN dbo.KhachHang kh ON hd.MaKH = kh.MaKH
                WHERE hd.NgayLap >= @TuNgay AND hd.NgayLap < @DenNgayExclusive
                  AND (@MaKH IS NULL OR hd.MaKH = @MaKH)
                  AND (@MaND IS NULL OR hd.MaND = @MaND)
                  AND (@TrangThai = '' OR hd.TrangThai = @TrangThai)
                  AND (@Keyword = '' OR hd.SoHD LIKE @Pattern OR ISNULL(kh.HoTen, N'Khách lẻ') LIKE @Pattern OR ISNULL(kh.SoDienThoai, '') LIKE @Pattern)
                ORDER BY hd.NgayLap DESC, hd.SoHD DESC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            string tt = string.IsNullOrWhiteSpace(trangThai) ? string.Empty : trangThai.Trim();
            List<HoaDonSummaryDTO> list = new List<HoaDonSummaryDTO>();

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@TuNgay", SqlDbType.DateTime).Value = tuNgay.Date;
                cmd.Parameters.Add("@DenNgayExclusive", SqlDbType.DateTime).Value = denNgay.Date.AddDays(1);
                cmd.Parameters.Add("@MaKH", SqlDbType.Int).Value = maKH.HasValue ? (object)maKH.Value : DBNull.Value;
                cmd.Parameters.Add("@MaND", SqlDbType.Int).Value = maND.HasValue ? (object)maND.Value : DBNull.Value;
                cmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 20).Value = tt;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 100).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 120).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(MapHoaDonSummary(r));
                    }
                }
            }
            return list;
        }

        public HoaDonChiTietViewDTO GetHoaDonChiTiet(string soHD)
        {
            const string sqlHeader = @"
                SELECT hd.SoHD, hd.NgayLap, hd.MaND, nd.HoTen AS TenNguoiLap,
                       hd.MaKH, ISNULL(kh.HoTen, N'Khách lẻ') AS TenKhachHang, kh.SoDienThoai AS SDTKhachHang,
                       hd.TongTienHang, hd.ChietKhau, hd.TongThanhToan, hd.SoTienDaTra, hd.TrangThai, hd.GhiChu
                FROM dbo.HoaDon hd
                INNER JOIN dbo.NguoiDung nd ON hd.MaND = nd.MaND
                LEFT JOIN dbo.KhachHang kh ON hd.MaKH = kh.MaKH
                WHERE hd.SoHD = @SoHD";

            const string sqlItems = @"
                SELECT ct.SoHD, ct.MaHang, hh.TenHang, dvt.TenDVT, ct.SoLuong, ct.GiaBan, ct.GiaVon, ct.ThanhTien
                FROM dbo.ChiTietHoaDon ct
                INNER JOIN dbo.HangHoa hh ON ct.MaHang = hh.MaHang
                INNER JOIN dbo.DonViTinh dvt ON hh.MaDVT = dvt.MaDVT
                WHERE ct.SoHD = @SoHD
                ORDER BY hh.TenHang ASC";

            HoaDonChiTietViewDTO result = null;
            using (SqlConnection conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (SqlCommand cmdH = new SqlCommand(sqlHeader, conn))
                {
                    cmdH.Parameters.Add("@SoHD", SqlDbType.VarChar, 20).Value = soHD;
                    using (SqlDataReader r = cmdH.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            result = new HoaDonChiTietViewDTO
                            {
                                Header = MapHoaDonSummary(r)
                            };
                        }
                    }
                }

                if (result == null) return null;

                using (SqlCommand cmdI = new SqlCommand(sqlItems, conn))
                {
                    cmdI.Parameters.Add("@SoHD", SqlDbType.VarChar, 20).Value = soHD;
                    using (SqlDataReader r = cmdI.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            result.Items.Add(new ChiTietHoaDon
                            {
                                SoHD = DbHelper.GetString(r, "SoHD"),
                                MaHang = DbHelper.GetString(r, "MaHang"),
                                TenHang = DbHelper.GetString(r, "TenHang"),
                                TenDVT = DbHelper.GetString(r, "TenDVT"),
                                SoLuong = DbHelper.GetInt(r, "SoLuong"),
                                GiaBan = DbHelper.GetDecimal(r, "GiaBan"),
                                GiaVon = DbHelper.GetDecimal(r, "GiaVon"),
                                ThanhTien = DbHelper.GetDecimal(r, "ThanhTien")
                            });
                        }
                    }
                }
            }
            return result;
        }

        private static HoaDonSummaryDTO MapHoaDonSummary(IDataRecord r)
        {
            return new HoaDonSummaryDTO
            {
                SoHD = DbHelper.GetString(r, "SoHD"),
                NgayLap = DbHelper.GetDateTime(r, "NgayLap"),
                MaND = DbHelper.GetInt(r, "MaND"),
                TenNguoiLap = DbHelper.GetString(r, "TenNguoiLap"),
                MaKH = DbHelper.GetNullableInt(r, "MaKH"),
                TenKhachHang = DbHelper.GetString(r, "TenKhachHang"),
                SDTKhachHang = DbHelper.GetString(r, "SDTKhachHang"),
                TongTienHang = DbHelper.GetDecimal(r, "TongTienHang"),
                ChietKhau = DbHelper.GetDecimal(r, "ChietKhau"),
                TongThanhToan = DbHelper.GetDecimal(r, "TongThanhToan"),
                SoTienDaTra = DbHelper.GetDecimal(r, "SoTienDaTra"),
                TrangThai = DbHelper.GetString(r, "TrangThai"),
                GhiChu = DbHelper.GetString(r, "GhiChu")
            };
        }
    }
}
