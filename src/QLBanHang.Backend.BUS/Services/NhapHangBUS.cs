using System;
using System.Collections.Generic;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.BUS.Services
{
    public class NhapHangBUS
    {
        private readonly PhieuNhapDAL _dal = new PhieuNhapDAL();
        private readonly AuthGuard _auth;

        public NhapHangBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        public string TaoPhieuNhap(int maNCC, decimal soTienDaTra, string ghiChu, List<CartItemDTO> items)
        {
            _auth.RequireAuthenticated();
            if (maNCC <= 0)
                throw new ArgumentException("Vui lòng chọn nhà cung cấp.");
            if (items == null || items.Count == 0)
                throw new ArgumentException("Danh sách hàng nhập đang trống.");
            if (soTienDaTra < 0m)
                throw new ArgumentException("Số tiền đã trả không được nhỏ hơn 0.");

            Dictionary<string, CartItemDTO> merged = new Dictionary<string, CartItemDTO>(StringComparer.OrdinalIgnoreCase);
            List<CartItemDTO> cleanItems = new List<CartItemDTO>();
            decimal tongTien = 0m;

            foreach (CartItemDTO item in items)
            {
                if (item.SoLuong <= 0)
                    throw new ArgumentException("Số lượng nhập của '" + item.TenHang + "' phải lớn hơn 0.");
                if (item.DonGia < 0m)
                    throw new ArgumentException("Giá nhập của '" + item.TenHang + "' không hợp lệ.");

                CartItemDTO existing;
                if (merged.TryGetValue(item.MaHang, out existing))
                {
                    existing.SoLuong += item.SoLuong;
                    existing.DonGia = item.DonGia;
                    existing.CapNhatGiaNhapMoi = existing.CapNhatGiaNhapMoi || item.CapNhatGiaNhapMoi;
                }
                else
                {
                    CartItemDTO copy = new CartItemDTO
                    {
                        MaHang = item.MaHang,
                        MaVach = item.MaVach,
                        TenHang = item.TenHang,
                        TenDVT = item.TenDVT,
                        SoLuong = item.SoLuong,
                        DonGia = item.DonGia,
                        CapNhatGiaNhapMoi = item.CapNhatGiaNhapMoi
                    };
                    merged.Add(item.MaHang, copy);
                    cleanItems.Add(copy);
                }
            }

            foreach (CartItemDTO item in cleanItems)
            {
                tongTien += item.SoLuong * item.DonGia;
            }

            if (soTienDaTra > tongTien)
                throw new ArgumentException("Số tiền đã trả không được lớn hơn tổng tiền phiếu nhập.");

            PhieuNhap pn = new PhieuNhap
            {
                MaNCC = maNCC,
                MaND = _auth.Session.MaND,
                TongTien = tongTien,
                SoTienDaTra = soTienDaTra,
                TrangThai = "Hiệu lực",
                GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim()
            };

            return _dal.TaoPhieuNhapTransaction(pn, cleanItems);
        }

        public List<PhieuNhapSummaryDTO> LayDanhSachPhieuNhap(
            DateTime tuNgay, DateTime denNgay, int? maNCC, int? maND, string trangThai, string keyword)
        {
            _auth.RequireAuthenticated();
            return _dal.GetPhieuNhapList(tuNgay, denNgay, maNCC, maND, trangThai, keyword);
        }

        public PhieuNhapChiTietViewDTO LayChiTietPhieuNhap(string maPN)
        {
            _auth.RequireAuthenticated();
            if (string.IsNullOrWhiteSpace(maPN))
                throw new ArgumentException("Mã phiếu nhập không hợp lệ.");
            return _dal.GetPhieuNhapChiTiet(maPN.Trim());
        }

        public void HuyPhieuNhap(string maPN)
        {
            _auth.RequireChuCuaHang();
            if (string.IsNullOrWhiteSpace(maPN))
                throw new ArgumentException("Mã phiếu nhập không hợp lệ.");
            _dal.HuyPhieuNhapTransaction(maPN.Trim(), _auth.Session.MaND);
        }
    }
}
