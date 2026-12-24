using System;
using System.Collections.Generic;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.BUS.Services
{
    public class BanHangBUS
    {
        private readonly HoaDonDAL _dal = new HoaDonDAL();
        private readonly AuthGuard _auth;

        public BanHangBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        public string TaoHoaDon(int? maKH, decimal chietKhau, decimal khachDua, string ghiChu, List<CartItemDTO> gioHang)
        {
            _auth.RequireAuthenticated();
            if (gioHang == null || gioHang.Count == 0)
                throw new ArgumentException("Giỏ hàng đang trống. Vui lòng thêm ít nhất một sản phẩm.");
            if (chietKhau < 0m)
                throw new ArgumentException("Chiết khấu không được nhỏ hơn 0.");
            if (khachDua < 0m)
                throw new ArgumentException("Số tiền khách đưa không được nhỏ hơn 0.");

            decimal tongTienHang = 0m;
            List<ChiTietHoaDon> chiTiets = new List<ChiTietHoaDon>();
            Dictionary<string, ChiTietHoaDon> merged = new Dictionary<string, ChiTietHoaDon>(StringComparer.OrdinalIgnoreCase);

            foreach (CartItemDTO item in gioHang)
            {
                if (item.SoLuong <= 0)
                    throw new ArgumentException("Số lượng bán của '" + item.TenHang + "' phải lớn hơn 0.");
                if (item.DonGia < 0m)
                    throw new ArgumentException("Đơn giá của '" + item.TenHang + "' không hợp lệ.");

                ChiTietHoaDon existing;
                if (merged.TryGetValue(item.MaHang, out existing))
                {
                    existing.SoLuong += item.SoLuong;
                    existing.ThanhTien = existing.SoLuong * existing.GiaBan;
                }
                else
                {
                    ChiTietHoaDon ct = new ChiTietHoaDon
                    {
                        MaHang = item.MaHang,
                        TenHang = item.TenHang,
                        TenDVT = item.TenDVT,
                        SoLuong = item.SoLuong,
                        GiaBan = item.DonGia,
                        GiaVon = item.GiaVon,
                        ThanhTien = item.SoLuong * item.DonGia
                    };
                    merged.Add(item.MaHang, ct);
                    chiTiets.Add(ct);
                }
            }

            foreach (ChiTietHoaDon ct in chiTiets)
            {
                tongTienHang += ct.ThanhTien;
            }

            if (chietKhau > tongTienHang)
                throw new ArgumentException("Chiết khấu không được lớn hơn tổng tiền hàng.");

            decimal tongThanhToan = tongTienHang - chietKhau;
            decimal soTienDaTra = khachDua >= tongThanhToan ? tongThanhToan : khachDua;

            if (soTienDaTra < tongThanhToan && !maKH.HasValue)
            {
                throw new InvalidOperationException("Khách lẻ bắt buộc thanh toán đủ (không thể ghi nợ). Vui lòng chọn khách hàng.");
            }

            HoaDon hd = new HoaDon
            {
                MaND = _auth.Session.MaND,
                MaKH = maKH,
                TongTienHang = tongTienHang,
                ChietKhau = chietKhau,
                TongThanhToan = tongThanhToan,
                SoTienDaTra = soTienDaTra,
                TrangThai = "Hiệu lực",
                GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim()
            };

            return _dal.TaoHoaDonTransaction(hd, chiTiets);
        }

        public List<HoaDonSummaryDTO> LayDanhSachHoaDon(
            DateTime tuNgay, DateTime denNgay, int? maKH, int? maND, string trangThai, string keyword)
        {
            _auth.RequireAuthenticated();
            return _dal.GetHoaDonList(tuNgay, denNgay, maKH, maND, trangThai, keyword);
        }

        public HoaDonChiTietViewDTO LayChiTietHoaDon(string soHD)
        {
            _auth.RequireAuthenticated();
            if (string.IsNullOrWhiteSpace(soHD))
                throw new ArgumentException("Số hóa đơn không hợp lệ.");
            return _dal.GetHoaDonChiTiet(soHD.Trim());
        }

        public void HuyHoaDon(string soHD)
        {
            _auth.RequireChuCuaHang();
            if (string.IsNullOrWhiteSpace(soHD))
                throw new ArgumentException("Số hóa đơn không hợp lệ.");
            _dal.HuyHoaDonTransaction(soHD.Trim(), _auth.Session.MaND);
        }
    }
}
