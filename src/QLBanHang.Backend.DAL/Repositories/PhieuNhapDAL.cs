using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.DAL.Repositories
{
    public class PhieuNhapDAL
    {
        public string TaoPhieuNhapTransaction(PhieuNhap pn, List<CartItemDTO> items)
        {
            using (SqlConnection conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string prefix = "PN" + DateTime.Now.ToString("yyyyMMdd");
                        const string sqlNextCode = @"
                            SELECT ISNULL(MAX(CAST(RIGHT(MaPN, 4) AS INT)), 0)
                            FROM dbo.PhieuNhap WITH (UPDLOCK, HOLDLOCK)
                            WHERE MaPN LIKE @PrefixPattern AND LEN(MaPN) = 14";

                        int maxSeq = 0;
                        using (SqlCommand cmdCode = new SqlCommand(sqlNextCode, conn, tran))
                        {
                            cmdCode.Parameters.Add("@PrefixPattern", SqlDbType.VarChar, 20).Value = prefix + "%";
                            object scalar = cmdCode.ExecuteScalar();
                            if (scalar != null && scalar != DBNull.Value)
                                maxSeq = Convert.ToInt32(scalar);
                        }
                        string maPN = prefix + (maxSeq + 1).ToString("D4");
                        pn.MaPN = maPN;

                        decimal tongTien = 0m;
                        foreach (CartItemDTO item in items)
                        {
                            tongTien += item.SoLuong * item.DonGia;
                        }
                        pn.TongTien = tongTien;

                        if (pn.SoTienDaTra > pn.TongTien)
                        {
                            throw new InvalidOperationException("Số tiền đã trả không được vượt quá tổng tiền phiếu nhập.");
                        }

                        const string sqlInsertPn = @"
                            INSERT INTO dbo.PhieuNhap
                                (MaPN, NgayNhap, MaNCC, MaND, TongTien, SoTienDaTra, TrangThai, GhiChu)
                            VALUES
                                (@MaPN, GETDATE(), @MaNCC, @MaND, @TongTien, @SoTienDaTra, N'Hiệu lực', @GhiChu)";

                        using (SqlCommand cmdPn = new SqlCommand(sqlInsertPn, conn, tran))
                        {
                            cmdPn.Parameters.Add("@MaPN", SqlDbType.VarChar, 20).Value = pn.MaPN;
                            cmdPn.Parameters.Add("@MaNCC", SqlDbType.Int).Value = pn.MaNCC;
                            cmdPn.Parameters.Add("@MaND", SqlDbType.Int).Value = pn.MaND;
                            cmdPn.Parameters.Add("@TongTien", SqlDbType.Decimal).Value = pn.TongTien;
                            cmdPn.Parameters.Add("@SoTienDaTra", SqlDbType.Decimal).Value = pn.SoTienDaTra;
                            cmdPn.Parameters.Add("@GhiChu", SqlDbType.NVarChar, 255).Value = DbHelper.DbNullOrValue(pn.GhiChu);
                            cmdPn.ExecuteNonQuery();
                        }

                        const string sqlInsertCt = @"
                            INSERT INTO dbo.ChiTietPhieuNhap (MaPN, MaHang, SoLuong, GiaNhap)
                            VALUES (@MaPN, @MaHang, @SoLuong, @GiaNhap)";

                        const string sqlUpdStockAndPrice = @"
                            UPDATE dbo.HangHoa
                            SET SoLuongTon = SoLuongTon + @SoLuong,
                                GiaNhap = CASE WHEN @UpdateGia = 1 THEN @GiaNhap ELSE GiaNhap END
                            WHERE MaHang = @MaHang";

                        foreach (CartItemDTO item in items)
                        {
                            using (SqlCommand cmdCt = new SqlCommand(sqlInsertCt, conn, tran))
                            {
                                cmdCt.Parameters.Add("@MaPN", SqlDbType.VarChar, 20).Value = maPN;
                                cmdCt.Parameters.Add("@MaHang", SqlDbType.VarChar, 20).Value = item.MaHang;
                                cmdCt.Parameters.Add("@SoLuong", SqlDbType.Int).Value = item.SoLuong;
                                cmdCt.Parameters.Add("@GiaNhap", SqlDbType.Decimal).Value = item.DonGia;
                                cmdCt.ExecuteNonQuery();
                            }

                            using (SqlCommand cmdUpd = new SqlCommand(sqlUpdStockAndPrice, conn, tran))
                            {
                                cmdUpd.Parameters.Add("@SoLuong", SqlDbType.Int).Value = item.SoLuong;
                                cmdUpd.Parameters.Add("@UpdateGia", SqlDbType.Bit).Value = item.CapNhatGiaNhapMoi;
                                cmdUpd.Parameters.Add("@GiaNhap", SqlDbType.Decimal).Value = item.DonGia;
                                cmdUpd.Parameters.Add("@MaHang", SqlDbType.VarChar, 20).Value = item.MaHang;
                                int rows = cmdUpd.ExecuteNonQuery();
                                if (rows == 0)
                                {
                                    throw new InvalidOperationException("Không tìm thấy hàng hóa mã: " + item.MaHang);
                                }
                            }
                        }

                        decimal conNo = pn.TongTien - pn.SoTienDaTra;
                        if (conNo > 0m)
                        {
                            const string sqlAddDebt = @"
                                UPDATE dbo.NhaCungCap
                                SET CongNo = CongNo + @ConNo
                                WHERE MaNCC = @MaNCC";

                            using (SqlCommand cmdDebt = new SqlCommand(sqlAddDebt, conn, tran))
                            {
                                cmdDebt.Parameters.Add("@ConNo", SqlDbType.Decimal).Value = conNo;
                                cmdDebt.Parameters.Add("@MaNCC", SqlDbType.Int).Value = pn.MaNCC;
                                cmdDebt.ExecuteNonQuery();
                            }
                        }

                        if (pn.SoTienDaTra > 0m)
                        {
                            const string sqlPay = @"
                                INSERT INTO dbo.LichSuThanhToan
                                    (MaPhieuLienQuan, LoaiDoiTuong, MaKH, MaNCC, MaND, SoTien, LoaiGiaoDich, GhiChu, ThoiGian)
                                VALUES
                                    (@MaPhieuLienQuan, N'NhaCungCap', NULL, @MaNCC, @MaND, @SoTien, N'Chi', @GhiChu, GETDATE())";

                            using (SqlCommand cmdPay = new SqlCommand(sqlPay, conn, tran))
                            {
                                cmdPay.Parameters.Add("@MaPhieuLienQuan", SqlDbType.VarChar, 20).Value = maPN;
                                cmdPay.Parameters.Add("@MaNCC", SqlDbType.Int).Value = pn.MaNCC;
                                cmdPay.Parameters.Add("@MaND", SqlDbType.Int).Value = pn.MaND;
                                cmdPay.Parameters.Add("@SoTien", SqlDbType.Decimal).Value = pn.SoTienDaTra;
                                cmdPay.Parameters.Add("@GhiChu", SqlDbType.NVarChar, 255).Value = "Thanh toán nhập hàng phiếu " + maPN;
                                cmdPay.ExecuteNonQuery();
                            }
                        }

                        tran.Commit();
                        return maPN;
                    }
                    catch
                    {
                        try { tran.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public void HuyPhieuNhapTransaction(string maPN, int maND)
        {
            using (SqlConnection conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        const string sqlGetPn = @"
                            SELECT MaPN, MaNCC, TongTien, SoTienDaTra, TrangThai
                            FROM dbo.PhieuNhap WITH (UPDLOCK, ROWLOCK)
                            WHERE MaPN = @MaPN";

                        int maNCC = 0;
                        decimal tongTien = 0m;
                        decimal soTienDaTra = 0m;
                        string trangThai = null;

                        using (SqlCommand cmdPn = new SqlCommand(sqlGetPn, conn, tran))
                        {
                            cmdPn.Parameters.Add("@MaPN", SqlDbType.VarChar, 20).Value = maPN;
                            using (SqlDataReader r = cmdPn.ExecuteReader())
                            {
                                if (!r.Read())
                                {
                                    throw new InvalidOperationException("Không tìm thấy phiếu nhập: " + maPN);
                                }
                                maNCC = DbHelper.GetInt(r, "MaNCC");
                                tongTien = DbHelper.GetDecimal(r, "TongTien");
                                soTienDaTra = DbHelper.GetDecimal(r, "SoTienDaTra");
                                trangThai = DbHelper.GetString(r, "TrangThai");
                            }
                        }

                        if (!string.Equals(trangThai, "Hiệu lực", StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException("Phiếu nhập " + maPN + " đã ở trạng thái '" + trangThai + "', không thể hủy.");
                        }

                        List<ChiTietPhieuNhap> items = new List<ChiTietPhieuNhap>();
                        const string sqlGetItems = @"
                            SELECT ct.MaHang, ct.SoLuong, hh.TenHang, hh.SoLuongTon
                            FROM dbo.ChiTietPhieuNhap ct
                            INNER JOIN dbo.HangHoa hh WITH (UPDLOCK, ROWLOCK) ON ct.MaHang = hh.MaHang
                            WHERE ct.MaPN = @MaPN";

                        using (SqlCommand cmdItems = new SqlCommand(sqlGetItems, conn, tran))
                        {
                            cmdItems.Parameters.Add("@MaPN", SqlDbType.VarChar, 20).Value = maPN;
                            using (SqlDataReader r = cmdItems.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    int soLuongNhap = DbHelper.GetInt(r, "SoLuong");
                                    int tonHienTai = DbHelper.GetInt(r, "SoLuongTon");
                                    string tenHang = DbHelper.GetString(r, "TenHang");
                                    if (tonHienTai < soLuongNhap)
                                    {
                                        throw new InvalidOperationException(
                                            string.Format("Không thể hủy phiếu nhập: Mặt hàng '{0}' hiện chỉ còn tồn {1}, không đủ để trừ hoàn {2}.",
                                                tenHang, tonHienTai, soLuongNhap));
                                    }
                                    items.Add(new ChiTietPhieuNhap
                                    {
                                        MaHang = DbHelper.GetString(r, "MaHang"),
                                        SoLuong = soLuongNhap
                                    });
                                }
                            }
                        }

                        const string sqlDeductStock = @"
                            UPDATE dbo.HangHoa
                            SET SoLuongTon = SoLuongTon - @SoLuong
                            WHERE MaHang = @MaHang";

                        foreach (ChiTietPhieuNhap item in items)
                        {
                            using (SqlCommand cmdSub = new SqlCommand(sqlDeductStock, conn, tran))
                            {
                                cmdSub.Parameters.Add("@SoLuong", SqlDbType.Int).Value = item.SoLuong;
                                cmdSub.Parameters.Add("@MaHang", SqlDbType.VarChar, 20).Value = item.MaHang;
                                cmdSub.ExecuteNonQuery();
                            }
                        }

                        decimal noConLai = tongTien - soTienDaTra;
                        if (noConLai > 0m)
                        {
                            const string sqlRevertDebt = @"
                                UPDATE dbo.NhaCungCap
                                SET CongNo = CASE WHEN CongNo >= @NoConLai THEN CongNo - @NoConLai ELSE 0 END
                                WHERE MaNCC = @MaNCC";

                            using (SqlCommand cmdDebt = new SqlCommand(sqlRevertDebt, conn, tran))
                            {
                                cmdDebt.Parameters.Add("@NoConLai", SqlDbType.Decimal).Value = noConLai;
                                cmdDebt.Parameters.Add("@MaNCC", SqlDbType.Int).Value = maNCC;
                                cmdDebt.ExecuteNonQuery();
                            }
                        }

                        if (soTienDaTra > 0m)
                        {
                            const string sqlRefund = @"
                                INSERT INTO dbo.LichSuThanhToan
                                    (MaPhieuLienQuan, LoaiDoiTuong, MaKH, MaNCC, MaND, SoTien, LoaiGiaoDich, GhiChu, ThoiGian)
                                VALUES
                                    (@MaPhieuLienQuan, N'NhaCungCap', NULL, @MaNCC, @MaND, @SoTien, N'Thu', @GhiChu, GETDATE())";

                            using (SqlCommand cmdRef = new SqlCommand(sqlRefund, conn, tran))
                            {
                                cmdRef.Parameters.Add("@MaPhieuLienQuan", SqlDbType.VarChar, 20).Value = maPN;
                                cmdRef.Parameters.Add("@MaNCC", SqlDbType.Int).Value = maNCC;
                                cmdRef.Parameters.Add("@MaND", SqlDbType.Int).Value = maND;
                                cmdRef.Parameters.Add("@SoTien", SqlDbType.Decimal).Value = soTienDaTra;
                                cmdRef.Parameters.Add("@GhiChu", SqlDbType.NVarChar, 255).Value = "NCC hoàn tiền do hủy phiếu nhập " + maPN;
                                cmdRef.ExecuteNonQuery();
                            }
                        }

                        const string sqlCancelPn = @"
                            UPDATE dbo.PhieuNhap
                            SET TrangThai = N'Đã hủy'
                            WHERE MaPN = @MaPN";

                        using (SqlCommand cmdCancel = new SqlCommand(sqlCancelPn, conn, tran))
                        {
                            cmdCancel.Parameters.Add("@MaPN", SqlDbType.VarChar, 20).Value = maPN;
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

        public List<PhieuNhapSummaryDTO> GetPhieuNhapList(DateTime tuNgay, DateTime denNgay, int? maNCC, int? maND, string trangThai, string keyword)
        {
            const string sql = @"
                SELECT pn.MaPN, pn.NgayNhap, pn.MaNCC, ncc.TenNCC,
                       pn.MaND, nd.HoTen AS TenNguoiLap,
                       pn.TongTien, pn.SoTienDaTra, pn.TrangThai, pn.GhiChu
                FROM dbo.PhieuNhap pn
                INNER JOIN dbo.NhaCungCap ncc ON pn.MaNCC = ncc.MaNCC
                INNER JOIN dbo.NguoiDung nd ON pn.MaND = nd.MaND
                WHERE pn.NgayNhap >= @TuNgay AND pn.NgayNhap < @DenNgayExclusive
                  AND (@MaNCC IS NULL OR pn.MaNCC = @MaNCC)
                  AND (@MaND IS NULL OR pn.MaND = @MaND)
                  AND (@TrangThai = '' OR pn.TrangThai = @TrangThai)
                  AND (@Keyword = '' OR pn.MaPN LIKE @Pattern OR ncc.TenNCC LIKE @Pattern)
                ORDER BY pn.NgayNhap DESC, pn.MaPN DESC";

            string kw = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            string tt = string.IsNullOrWhiteSpace(trangThai) ? string.Empty : trangThai.Trim();
            List<PhieuNhapSummaryDTO> list = new List<PhieuNhapSummaryDTO>();

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@TuNgay", SqlDbType.DateTime).Value = tuNgay.Date;
                cmd.Parameters.Add("@DenNgayExclusive", SqlDbType.DateTime).Value = denNgay.Date.AddDays(1);
                cmd.Parameters.Add("@MaNCC", SqlDbType.Int).Value = maNCC.HasValue ? (object)maNCC.Value : DBNull.Value;
                cmd.Parameters.Add("@MaND", SqlDbType.Int).Value = maND.HasValue ? (object)maND.Value : DBNull.Value;
                cmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 20).Value = tt;
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 150).Value = kw;
                cmd.Parameters.Add("@Pattern", SqlDbType.NVarChar, 170).Value = "%" + kw + "%";
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) list.Add(MapPhieuNhapSummary(r));
                }
            }
            return list;
        }

        public PhieuNhapChiTietViewDTO GetPhieuNhapChiTiet(string maPN)
        {
            const string sqlHeader = @"
                SELECT pn.MaPN, pn.NgayNhap, pn.MaNCC, ncc.TenNCC,
                       pn.MaND, nd.HoTen AS TenNguoiLap,
                       pn.TongTien, pn.SoTienDaTra, pn.TrangThai, pn.GhiChu
                FROM dbo.PhieuNhap pn
                INNER JOIN dbo.NhaCungCap ncc ON pn.MaNCC = ncc.MaNCC
                INNER JOIN dbo.NguoiDung nd ON pn.MaND = nd.MaND
                WHERE pn.MaPN = @MaPN";

            const string sqlItems = @"
                SELECT ct.MaPN, ct.MaHang, hh.TenHang, dvt.TenDVT, ct.SoLuong, ct.GiaNhap, ct.ThanhTien
                FROM dbo.ChiTietPhieuNhap ct
                INNER JOIN dbo.HangHoa hh ON ct.MaHang = hh.MaHang
                INNER JOIN dbo.DonViTinh dvt ON hh.MaDVT = dvt.MaDVT
                WHERE ct.MaPN = @MaPN
                ORDER BY hh.TenHang ASC";

            PhieuNhapChiTietViewDTO result = null;
            using (SqlConnection conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (SqlCommand cmdH = new SqlCommand(sqlHeader, conn))
                {
                    cmdH.Parameters.Add("@MaPN", SqlDbType.VarChar, 20).Value = maPN;
                    using (SqlDataReader r = cmdH.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            result = new PhieuNhapChiTietViewDTO
                            {
                                Header = MapPhieuNhapSummary(r)
                            };
                        }
                    }
                }

                if (result == null) return null;

                using (SqlCommand cmdI = new SqlCommand(sqlItems, conn))
                {
                    cmdI.Parameters.Add("@MaPN", SqlDbType.VarChar, 20).Value = maPN;
                    using (SqlDataReader r = cmdI.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            result.Items.Add(new ChiTietPhieuNhap
                            {
                                MaPN = DbHelper.GetString(r, "MaPN"),
                                MaHang = DbHelper.GetString(r, "MaHang"),
                                TenHang = DbHelper.GetString(r, "TenHang"),
                                TenDVT = DbHelper.GetString(r, "TenDVT"),
                                SoLuong = DbHelper.GetInt(r, "SoLuong"),
                                GiaNhap = DbHelper.GetDecimal(r, "GiaNhap"),
                                ThanhTien = DbHelper.GetDecimal(r, "ThanhTien")
                            });
                        }
                    }
                }
            }
            return result;
        }

        private static PhieuNhapSummaryDTO MapPhieuNhapSummary(IDataRecord r)
        {
            return new PhieuNhapSummaryDTO
            {
                MaPN = DbHelper.GetString(r, "MaPN"),
                NgayNhap = DbHelper.GetDateTime(r, "NgayNhap"),
                MaNCC = DbHelper.GetInt(r, "MaNCC"),
                TenNCC = DbHelper.GetString(r, "TenNCC"),
                MaND = DbHelper.GetInt(r, "MaND"),
                TenNguoiLap = DbHelper.GetString(r, "TenNguoiLap"),
                TongTien = DbHelper.GetDecimal(r, "TongTien"),
                SoTienDaTra = DbHelper.GetDecimal(r, "SoTienDaTra"),
                TrangThai = DbHelper.GetString(r, "TrangThai"),
                GhiChu = DbHelper.GetString(r, "GhiChu")
            };
        }
    }
}
