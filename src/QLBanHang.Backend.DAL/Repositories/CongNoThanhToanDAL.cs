using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class CongNoThanhToanDAL
    {
        public List<CongNoDoiTuongDTO> GetCongNoKhachHang(int hanNoNgay, bool chiConNo, string keyword)
        {
            const string sql = @"
                ;WITH NoCuNhat AS (
                    SELECT MaKH, MIN(NgayLap) AS NgayNoCuNhat
                    FROM dbo.HoaDon
                    WHERE TrangThai = N'Hiệu lực' AND MaKH IS NOT NULL AND TongThanhToan > SoTienDaTra
                    GROUP BY MaKH
                )
                SELECT kh.MaKH, kh.HoTen, kh.SoDienThoai, kh.DiaChi, kh.CongNo,
                       nc.NgayNoCuNhat,
                       CASE WHEN kh.CongNo > 0 AND nc.NgayNoCuNhat IS NOT NULL
                            THEN DATEDIFF(DAY, nc.NgayNoCuNhat, GETDATE())
                            ELSE 0 END AS SoNgayNo,
                       CASE WHEN kh.CongNo > 0 AND nc.NgayNoCuNhat IS NOT NULL
                                 AND DATEDIFF(DAY, nc.NgayNoCuNhat, GETDATE()) > @HanNoNgay
                            THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS QuaHan
                FROM dbo.KhachHang kh
                LEFT JOIN NoCuNhat nc ON kh.MaKH = nc.MaKH
                WHERE kh.TrangThai = 1
                  AND (@ChiConNo = 0 OR kh.CongNo > 0)
                  AND (@Keyword = '' OR kh.HoTen LIKE @Pattern OR kh.SoDienThoai LIKE @Pattern)
                ORDER BY QuaHan DESC, kh.CongNo DESC, kh.HoTen ASC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            List<CongNoDoiTuongDTO> list = new List<CongNoDoiTuongDTO>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@HanNoNgay", SqlDbType.Int).Value = hanNoNgay;
                cmd.Parameters.Add("@ChiConNo", SqlDbType.Bit).Value = chiConNo;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 100).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 120).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new CongNoDoiTuongDTO
                        {
                            LoaiDoiTuong = "KhachHang",
                            MaDoiTuong = DbHelper.GetInt(r, "MaKH"),
                            TenDoiTuong = DbHelper.GetString(r, "HoTen"),
                            SoDienThoai = DbHelper.GetString(r, "SoDienThoai"),
                            DiaChi = DbHelper.GetString(r, "DiaChi"),
                            CongNo = DbHelper.GetDecimal(r, "CongNo"),
                            NgayNoCuNhat = DbHelper.GetNullableDateTime(r, "NgayNoCuNhat"),
                            SoNgayNo = DbHelper.GetInt(r, "SoNgayNo"),
                            QuaHan = DbHelper.GetBool(r, "QuaHan")
                        });
                    }
                }
            }
            return list;
        }

        public List<CongNoDoiTuongDTO> GetCongNoNhaCungCap(int hanNoNgay, bool chiConNo, string keyword)
        {
            const string sql = @"
                ;WITH NoCuNhat AS (
                    SELECT MaNCC, MIN(NgayNhap) AS NgayNoCuNhat
                    FROM dbo.PhieuNhap
                    WHERE TrangThai = N'Hiệu lực' AND TongTien > SoTienDaTra
                    GROUP BY MaNCC
                )
                SELECT ncc.MaNCC, ncc.TenNCC, ncc.SoDienThoai, ncc.DiaChi, ncc.CongNo,
                       nc.NgayNoCuNhat,
                       CASE WHEN ncc.CongNo > 0 AND nc.NgayNoCuNhat IS NOT NULL
                            THEN DATEDIFF(DAY, nc.NgayNoCuNhat, GETDATE())
                            ELSE 0 END AS SoNgayNo,
                       CASE WHEN ncc.CongNo > 0 AND nc.NgayNoCuNhat IS NOT NULL
                                 AND DATEDIFF(DAY, nc.NgayNoCuNhat, GETDATE()) > @HanNoNgay
                            THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS QuaHan
                FROM dbo.NhaCungCap ncc
                LEFT JOIN NoCuNhat nc ON ncc.MaNCC = nc.MaNCC
                WHERE ncc.TrangThai = 1
                  AND (@ChiConNo = 0 OR ncc.CongNo > 0)
                  AND (@Keyword = '' OR ncc.TenNCC LIKE @Pattern OR ncc.SoDienThoai LIKE @Pattern)
                ORDER BY QuaHan DESC, ncc.CongNo DESC, ncc.TenNCC ASC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            List<CongNoDoiTuongDTO> list = new List<CongNoDoiTuongDTO>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@HanNoNgay", SqlDbType.Int).Value = hanNoNgay;
                cmd.Parameters.Add("@ChiConNo", SqlDbType.Bit).Value = chiConNo;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 150).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 170).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new CongNoDoiTuongDTO
                        {
                            LoaiDoiTuong = "NhaCungCap",
                            MaDoiTuong = DbHelper.GetInt(r, "MaNCC"),
                            TenDoiTuong = DbHelper.GetString(r, "TenNCC"),
                            SoDienThoai = DbHelper.GetString(r, "SoDienThoai"),
                            DiaChi = DbHelper.GetString(r, "DiaChi"),
                            CongNo = DbHelper.GetDecimal(r, "CongNo"),
                            NgayNoCuNhat = DbHelper.GetNullableDateTime(r, "NgayNoCuNhat"),
                            SoNgayNo = DbHelper.GetInt(r, "SoNgayNo"),
                            QuaHan = DbHelper.GetBool(r, "QuaHan")
                        });
                    }
                }
            }
            return list;
        }

        public List<CongNoPhieuItemDTO> GetChiTietNoKhachHang(int maKH, int hanNoNgay)
        {
            const string sql = @"
                SELECT SoHD AS MaPhieu, NgayLap AS NgayPhieu, TongThanhToan AS TongTien, SoTienDaTra AS DaTra,
                       (TongThanhToan - SoTienDaTra) AS ConNo,
                       DATEDIFF(DAY, NgayLap, GETDATE()) AS SoNgayNo,
                       CASE WHEN DATEDIFF(DAY, NgayLap, GETDATE()) > @HanNoNgay THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS QuaHan,
                       GhiChu
                FROM dbo.HoaDon
                WHERE MaKH = @MaKH AND TrangThai = N'Hiệu lực' AND TongThanhToan > SoTienDaTra
                ORDER BY NgayLap ASC, SoHD ASC";

            return ExecutePhieuNoQuery(sql, "@MaKH", maKH, hanNoNgay);
        }

        public List<CongNoPhieuItemDTO> GetChiTietNoNhaCungCap(int maNCC, int hanNoNgay)
        {
            const string sql = @"
                SELECT MaPN AS MaPhieu, NgayNhap AS NgayPhieu, TongTien, SoTienDaTra AS DaTra,
                       (TongTien - SoTienDaTra) AS ConNo,
                       DATEDIFF(DAY, NgayNhap, GETDATE()) AS SoNgayNo,
                       CASE WHEN DATEDIFF(DAY, NgayNhap, GETDATE()) > @HanNoNgay THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS QuaHan,
                       GhiChu
                FROM dbo.PhieuNhap
                WHERE MaNCC = @MaNCC AND TrangThai = N'Hiệu lực' AND TongTien > SoTienDaTra
                ORDER BY NgayNhap ASC, MaPN ASC";

            return ExecutePhieuNoQuery(sql, "@MaNCC", maNCC, hanNoNgay);
        }

        private List<CongNoPhieuItemDTO> ExecutePhieuNoQuery(string sql, string idParamName, int idValue, int hanNoNgay)
        {
            List<CongNoPhieuItemDTO> list = new List<CongNoPhieuItemDTO>();
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add(idParamName, SqlDbType.Int).Value = idValue;
                cmd.Parameters.Add("@HanNoNgay", SqlDbType.Int).Value = hanNoNgay;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new CongNoPhieuItemDTO
                        {
                            MaPhieu = DbHelper.GetString(r, "MaPhieu"),
                            NgayPhieu = DbHelper.GetDateTime(r, "NgayPhieu"),
                            TongTien = DbHelper.GetDecimal(r, "TongTien"),
                            DaTra = DbHelper.GetDecimal(r, "DaTra"),
                            ConNo = DbHelper.GetDecimal(r, "ConNo"),
                            SoNgayNo = DbHelper.GetInt(r, "SoNgayNo"),
                            QuaHan = DbHelper.GetBool(r, "QuaHan"),
                            GhiChu = DbHelper.GetString(r, "GhiChu")
                        });
                    }
                }
            }
            return list;
        }

        public void ThanhToanNoKhachHangTransaction(int maKH, decimal soTien, int maND, string ghiChu)
        {
            using (SqlConnection conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        const string sqlCheck = @"
                            SELECT HoTen, CongNo
                            FROM dbo.KhachHang WITH (UPDLOCK, ROWLOCK)
                            WHERE MaKH = @MaKH";

                        string hoTen = string.Empty;
                        decimal congNo = 0m;
                        using (SqlCommand cmd = new SqlCommand(sqlCheck, conn, tran))
                        {
                            cmd.Parameters.Add("@MaKH", SqlDbType.Int).Value = maKH;
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                if (!r.Read()) throw new InvalidOperationException("Không tìm thấy khách hàng.");
                                hoTen = DbHelper.GetString(r, "HoTen");
                                congNo = DbHelper.GetDecimal(r, "CongNo");
                            }
                        }

                        if (soTien <= 0m || soTien > congNo)
                        {
                            throw new InvalidOperationException("Số tiền thu phải lớn hơn 0 và không vượt quá công nợ hiện tại (" + congNo.ToString("#,##0") + " ₫).");
                        }

                        const string sqlUpdKh = @"
                            UPDATE dbo.KhachHang
                            SET CongNo = CongNo - @SoTien
                            WHERE MaKH = @MaKH";

                        using (SqlCommand cmdUpd = new SqlCommand(sqlUpdKh, conn, tran))
                        {
                            cmdUpd.Parameters.Add("@SoTien", SqlDbType.Decimal).Value = soTien;
                            cmdUpd.Parameters.Add("@MaKH", SqlDbType.Int).Value = maKH;
                            cmdUpd.ExecuteNonQuery();
                        }

                        // FIFO allocate payment across unpaid invoices
                        const string sqlOpenHd = @"
                            SELECT SoHD, (TongThanhToan - SoTienDaTra) AS ConNo
                            FROM dbo.HoaDon WITH (UPDLOCK, ROWLOCK)
                            WHERE MaKH = @MaKH AND TrangThai = N'Hiệu lực' AND TongThanhToan > SoTienDaTra
                            ORDER BY NgayLap ASC, SoHD ASC";

                        List<KeyValuePair<string, decimal>> openInvoices = new List<KeyValuePair<string, decimal>>();
                        using (SqlCommand cmdOpen = new SqlCommand(sqlOpenHd, conn, tran))
                        {
                            cmdOpen.Parameters.Add("@MaKH", SqlDbType.Int).Value = maKH;
                            using (SqlDataReader r = cmdOpen.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    openInvoices.Add(new KeyValuePair<string, decimal>(
                                        DbHelper.GetString(r, "SoHD"),
                                        DbHelper.GetDecimal(r, "ConNo")));
                                }
                            }
                        }

                        decimal remaining = soTien;
                        string firstDoc = null;
                        const string sqlAllocHd = @"
                            UPDATE dbo.HoaDon
                            SET SoTienDaTra = SoTienDaTra + @Alloc
                            WHERE SoHD = @SoHD";

                        foreach (KeyValuePair<string, decimal> inv in openInvoices)
                        {
                            if (remaining <= 0m) break;
                            decimal alloc = remaining >= inv.Value ? inv.Value : remaining;
                            if (firstDoc == null) firstDoc = inv.Key;

                            using (SqlCommand cmdAlloc = new SqlCommand(sqlAllocHd, conn, tran))
                            {
                                cmdAlloc.Parameters.Add("@Alloc", SqlDbType.Decimal).Value = alloc;
                                cmdAlloc.Parameters.Add("@SoHD", SqlDbType.VarChar, 20).Value = inv.Key;
                                cmdAlloc.ExecuteNonQuery();
                            }
                            remaining -= alloc;
                        }

                        const string sqlLog = @"
                            INSERT INTO dbo.LichSuThanhToan
                                (MaPhieuLienQuan, LoaiDoiTuong, MaKH, MaNCC, MaND, SoTien, LoaiGiaoDich, GhiChu, ThoiGian)
                            VALUES
                                (@MaPhieuLienQuan, N'KhachHang', @MaKH, NULL, @MaND, @SoTien, N'Thu', @GhiChu, GETDATE())";

                        using (SqlCommand cmdLog = new SqlCommand(sqlLog, conn, tran))
                        {
                            cmdLog.Parameters.Add("@MaPhieuLienQuan", SqlDbType.VarChar, 20).Value = DbHelper.DbNullOrValue(firstDoc);
                            cmdLog.Parameters.Add("@MaKH", SqlDbType.Int).Value = maKH;
                            cmdLog.Parameters.Add("@MaND", SqlDbType.Int).Value = maND;
                            cmdLog.Parameters.Add("@SoTien", SqlDbType.Decimal).Value = soTien;
                            cmdLog.Parameters.Add("@GhiChu", SqlDbType.NVarChar, 255).Value =
                                string.IsNullOrWhiteSpace(ghiChu) ? ("Thu nợ khách hàng " + hoTen) : ghiChu.Trim();
                            cmdLog.ExecuteNonQuery();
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

        public void ThanhToanNoNhaCungCapTransaction(int maNCC, decimal soTien, int maND, string ghiChu)
        {
            using (SqlConnection conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        const string sqlCheck = @"
                            SELECT TenNCC, CongNo
                            FROM dbo.NhaCungCap WITH (UPDLOCK, ROWLOCK)
                            WHERE MaNCC = @MaNCC";

                        string tenNCC = string.Empty;
                        decimal congNo = 0m;
                        using (SqlCommand cmd = new SqlCommand(sqlCheck, conn, tran))
                        {
                            cmd.Parameters.Add("@MaNCC", SqlDbType.Int).Value = maNCC;
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                if (!r.Read()) throw new InvalidOperationException("Không tìm thấy nhà cung cấp.");
                                tenNCC = DbHelper.GetString(r, "TenNCC");
                                congNo = DbHelper.GetDecimal(r, "CongNo");
                            }
                        }

                        if (soTien <= 0m || soTien > congNo)
                        {
                            throw new InvalidOperationException("Số tiền trả phải lớn hơn 0 và không vượt quá công nợ hiện tại (" + congNo.ToString("#,##0") + " ₫).");
                        }

                        const string sqlUpdNcc = @"
                            UPDATE dbo.NhaCungCap
                            SET CongNo = CongNo - @SoTien
                            WHERE MaNCC = @MaNCC";

                        using (SqlCommand cmdUpd = new SqlCommand(sqlUpdNcc, conn, tran))
                        {
                            cmdUpd.Parameters.Add("@SoTien", SqlDbType.Decimal).Value = soTien;
                            cmdUpd.Parameters.Add("@MaNCC", SqlDbType.Int).Value = maNCC;
                            cmdUpd.ExecuteNonQuery();
                        }

                        const string sqlOpenPn = @"
                            SELECT MaPN, (TongTien - SoTienDaTra) AS ConNo
                            FROM dbo.PhieuNhap WITH (UPDLOCK, ROWLOCK)
                            WHERE MaNCC = @MaNCC AND TrangThai = N'Hiệu lực' AND TongTien > SoTienDaTra
                            ORDER BY NgayNhap ASC, MaPN ASC";

                        List<KeyValuePair<string, decimal>> openReceipts = new List<KeyValuePair<string, decimal>>();
                        using (SqlCommand cmdOpen = new SqlCommand(sqlOpenPn, conn, tran))
                        {
                            cmdOpen.Parameters.Add("@MaNCC", SqlDbType.Int).Value = maNCC;
                            using (SqlDataReader r = cmdOpen.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    openReceipts.Add(new KeyValuePair<string, decimal>(
                                        DbHelper.GetString(r, "MaPN"),
                                        DbHelper.GetDecimal(r, "ConNo")));
                                }
                            }
                        }

                        decimal remaining = soTien;
                        string firstDoc = null;
                        const string sqlAllocPn = @"
                            UPDATE dbo.PhieuNhap
                            SET SoTienDaTra = SoTienDaTra + @Alloc
                            WHERE MaPN = @MaPN";

                        foreach (KeyValuePair<string, decimal> pn in openReceipts)
                        {
                            if (remaining <= 0m) break;
                            decimal alloc = remaining >= pn.Value ? pn.Value : remaining;
                            if (firstDoc == null) firstDoc = pn.Key;

                            using (SqlCommand cmdAlloc = new SqlCommand(sqlAllocPn, conn, tran))
                            {
                                cmdAlloc.Parameters.Add("@Alloc", SqlDbType.Decimal).Value = alloc;
                                cmdAlloc.Parameters.Add("@MaPN", SqlDbType.VarChar, 20).Value = pn.Key;
                                cmdAlloc.ExecuteNonQuery();
                            }
                            remaining -= alloc;
                        }

                        const string sqlLog = @"
                            INSERT INTO dbo.LichSuThanhToan
                                (MaPhieuLienQuan, LoaiDoiTuong, MaKH, MaNCC, MaND, SoTien, LoaiGiaoDich, GhiChu, ThoiGian)
                            VALUES
                                (@MaPhieuLienQuan, N'NhaCungCap', NULL, @MaNCC, @MaND, @SoTien, N'Chi', @GhiChu, GETDATE())";

                        using (SqlCommand cmdLog = new SqlCommand(sqlLog, conn, tran))
                        {
                            cmdLog.Parameters.Add("@MaPhieuLienQuan", SqlDbType.VarChar, 20).Value = DbHelper.DbNullOrValue(firstDoc);
                            cmdLog.Parameters.Add("@MaNCC", SqlDbType.Int).Value = maNCC;
                            cmdLog.Parameters.Add("@MaND", SqlDbType.Int).Value = maND;
                            cmdLog.Parameters.Add("@SoTien", SqlDbType.Decimal).Value = soTien;
                            cmdLog.Parameters.Add("@GhiChu", SqlDbType.NVarChar, 255).Value =
                                string.IsNullOrWhiteSpace(ghiChu) ? ("Trả nợ nhà cung cấp " + tenNCC) : ghiChu.Trim();
                            cmdLog.ExecuteNonQuery();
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

        public void InsertThuChiKhac(LichSuThanhToan item)
        {
            const string sql = @"
                INSERT INTO dbo.LichSuThanhToan
                    (MaPhieuLienQuan, LoaiDoiTuong, MaKH, MaNCC, MaND, SoTien, LoaiGiaoDich, GhiChu, ThoiGian)
                VALUES
                    (@MaPhieuLienQuan, N'Khac', NULL, NULL, @MaND, @SoTien, @LoaiGiaoDich, @GhiChu, GETDATE())";

            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@MaPhieuLienQuan", SqlDbType.VarChar, 20) { Value = DbHelper.DbNullOrValue(item.MaPhieuLienQuan) },
                new SqlParameter("@MaND", SqlDbType.Int) { Value = item.MaND },
                new SqlParameter("@SoTien", SqlDbType.Decimal) { Value = item.SoTien },
                new SqlParameter("@LoaiGiaoDich", SqlDbType.NVarChar, 10) { Value = item.LoaiGiaoDich },
                new SqlParameter("@GhiChu", SqlDbType.NVarChar, 255) { Value = DbHelper.DbNullOrValue(item.GhiChu) });
        }

        public List<LichSuThanhToanViewDTO> GetLichSuThanhToan(
            DateTime tuNgay, DateTime denNgay, string loaiDoiTuong, string loaiGiaoDich, string keyword)
        {
            const string sql = @"
                SELECT ls.MaTT, ls.MaPhieuLienQuan, ls.LoaiDoiTuong,
                       ls.MaKH, kh.HoTen AS TenKhachHang,
                       ls.MaNCC, ncc.TenNCC,
                       ls.MaND, nd.HoTen AS TenNguoiThucHien,
                       ls.SoTien, ls.LoaiGiaoDich, ls.GhiChu, ls.ThoiGian
                FROM dbo.LichSuThanhToan ls
                INNER JOIN dbo.NguoiDung nd ON ls.MaND = nd.MaND
                LEFT JOIN dbo.KhachHang kh ON ls.MaKH = kh.MaKH
                LEFT JOIN dbo.NhaCungCap ncc ON ls.MaNCC = ncc.MaNCC
                WHERE ls.ThoiGian >= @TuNgay AND ls.ThoiGian < @DenNgayExclusive
                  AND (@LoaiDoiTuong = '' OR ls.LoaiDoiTuong = @LoaiDoiTuong)
                  AND (@LoaiGiaoDich = '' OR ls.LoaiGiaoDich = @LoaiGiaoDich)
                  AND (@Keyword = ''
                       OR ISNULL(ls.MaPhieuLienQuan, '') LIKE @Pattern
                       OR ISNULL(ls.GhiChu, '') LIKE @Pattern
                       OR ISNULL(kh.HoTen, '') LIKE @Pattern
                       OR ISNULL(ncc.TenNCC, '') LIKE @Pattern)
                ORDER BY ls.ThoiGian DESC, ls.MaTT DESC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            string ldt = string.IsNullOrWhiteSpace(loaiDoiTuong) ? string.Empty : loaiDoiTuong.Trim();
            string lgd = string.IsNullOrWhiteSpace(loaiGiaoDich) ? string.Empty : loaiGiaoDich.Trim();
            List<LichSuThanhToanViewDTO> list = new List<LichSuThanhToanViewDTO>();

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@TuNgay", SqlDbType.DateTime).Value = tuNgay.Date;
                cmd.Parameters.Add("@DenNgayExclusive", SqlDbType.DateTime).Value = denNgay.Date.AddDays(1);
                cmd.Parameters.Add("@LoaiDoiTuong", SqlDbType.NVarChar, 20).Value = ldt;
                cmd.Parameters.Add("@LoaiGiaoDich", SqlDbType.NVarChar, 10).Value = lgd;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 100).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 120).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new LichSuThanhToanViewDTO
                        {
                            MaTT = DbHelper.GetLong(r, "MaTT"),
                            MaPhieuLienQuan = DbHelper.GetString(r, "MaPhieuLienQuan"),
                            LoaiDoiTuong = DbHelper.GetString(r, "LoaiDoiTuong"),
                            MaKH = DbHelper.GetNullableInt(r, "MaKH"),
                            TenKhachHang = DbHelper.GetString(r, "TenKhachHang"),
                            MaNCC = DbHelper.GetNullableInt(r, "MaNCC"),
                            TenNCC = DbHelper.GetString(r, "TenNCC"),
                            MaND = DbHelper.GetInt(r, "MaND"),
                            TenNguoiThucHien = DbHelper.GetString(r, "TenNguoiThucHien"),
                            SoTien = DbHelper.GetDecimal(r, "SoTien"),
                            LoaiGiaoDich = DbHelper.GetString(r, "LoaiGiaoDich"),
                            GhiChu = DbHelper.GetString(r, "GhiChu"),
                            ThoiGian = DbHelper.GetDateTime(r, "ThoiGian")
                        });
                    }
                }
            }
            return list;
        }
    }
}
