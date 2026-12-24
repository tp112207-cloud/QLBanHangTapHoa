using System;
using System.Collections.Generic;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.BUS.Services
{
    public class KhachHangBUS
    {
        private readonly KhachHangDAL _dal = new KhachHangDAL();
        private readonly AuthGuard _auth;

        public KhachHangBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        public List<KhachHang> LayDanhSach(bool? chiHoatDong, string keyword)
        {
            _auth.RequireAuthenticated();
            return _dal.GetAll(chiHoatDong, keyword);
        }

        public int Them(KhachHang kh)
        {
            _auth.RequireAuthenticated();
            Validate(kh);
            if (!string.IsNullOrEmpty(kh.SoDienThoai) && _dal.ExistsSoDienThoai(kh.SoDienThoai, 0))
                throw new InvalidOperationException("Số điện thoại '" + kh.SoDienThoai + "' đã tồn tại ở khách hàng khác.");
            return _dal.Insert(kh);
        }

        public void CapNhat(KhachHang kh)
        {
            _auth.RequireAuthenticated();
            if (kh == null || kh.MaKH <= 0) throw new ArgumentException("Khách hàng không hợp lệ.");
            Validate(kh);
            if (!string.IsNullOrEmpty(kh.SoDienThoai) && _dal.ExistsSoDienThoai(kh.SoDienThoai, kh.MaKH))
                throw new InvalidOperationException("Số điện thoại '" + kh.SoDienThoai + "' đã tồn tại ở khách hàng khác.");
            _dal.Update(kh);
        }

        public void XoaMem(int maKH)
        {
            _auth.RequireChuCuaHang();
            if (maKH <= 0) throw new ArgumentException("Mã khách hàng không hợp lệ.");
            _dal.SoftDelete(maKH);
        }

        private static void Validate(KhachHang kh)
        {
            if (kh == null) throw new ArgumentNullException(nameof(kh));
            if (string.IsNullOrWhiteSpace(kh.HoTen))
                throw new ArgumentException("Họ tên khách hàng không được để trống.");
            kh.HoTen = kh.HoTen.Trim();
            kh.SoDienThoai = string.IsNullOrWhiteSpace(kh.SoDienThoai) ? null : kh.SoDienThoai.Trim();
            kh.DiaChi = string.IsNullOrWhiteSpace(kh.DiaChi) ? null : kh.DiaChi.Trim();
            kh.GhiChu = string.IsNullOrWhiteSpace(kh.GhiChu) ? null : kh.GhiChu.Trim();
        }
    }
}
