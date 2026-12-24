using System;
using System.Collections.Generic;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.BUS.Services
{
    public class DanhMucBUS
    {
        private readonly LoaiHangDAL _loaiDal = new LoaiHangDAL();
        private readonly DonViTinhDAL _dvtDal = new DonViTinhDAL();
        private readonly AuthGuard _auth;

        public DanhMucBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        public List<LoaiHang> LayTatCaLoaiHang(bool? chiHoatDong, string keyword)
        {
            _auth.RequireAuthenticated();
            return _loaiDal.GetAll(chiHoatDong, keyword);
        }

        public int ThemLoaiHang(LoaiHang lh)
        {
            _auth.RequireAuthenticated();
            if (lh == null || string.IsNullOrWhiteSpace(lh.TenLoai))
                throw new ArgumentException("Tên loại hàng không được để trống.");

            lh.TenLoai = lh.TenLoai.Trim();
            lh.MoTa = string.IsNullOrWhiteSpace(lh.MoTa) ? null : lh.MoTa.Trim();

            if (_loaiDal.ExistsTenLoai(lh.TenLoai, 0))
                throw new InvalidOperationException("Loại hàng '" + lh.TenLoai + "' đã tồn tại.");

            return _loaiDal.Insert(lh);
        }

        public void CapNhatLoaiHang(LoaiHang lh)
        {
            _auth.RequireAuthenticated();
            if (lh == null || lh.MaLoai <= 0)
                throw new ArgumentException("Loại hàng không hợp lệ.");
            if (string.IsNullOrWhiteSpace(lh.TenLoai))
                throw new ArgumentException("Tên loại hàng không được để trống.");

            lh.TenLoai = lh.TenLoai.Trim();
            lh.MoTa = string.IsNullOrWhiteSpace(lh.MoTa) ? null : lh.MoTa.Trim();

            if (_loaiDal.ExistsTenLoai(lh.TenLoai, lh.MaLoai))
                throw new InvalidOperationException("Loại hàng '" + lh.TenLoai + "' đã tồn tại.");

            _loaiDal.Update(lh);
        }

        public void XoaMemLoaiHang(int maLoai)
        {
            _auth.RequireChuCuaHang();
            if (maLoai <= 0) throw new ArgumentException("Mã loại hàng không hợp lệ.");
            _loaiDal.SoftDelete(maLoai);
        }

        public List<DonViTinh> LayTatCaDonViTinh(bool? chiHoatDong, string keyword)
        {
            _auth.RequireAuthenticated();
            return _dvtDal.GetAll(chiHoatDong, keyword);
        }

        public int ThemDonViTinh(DonViTinh dvt)
        {
            _auth.RequireAuthenticated();
            if (dvt == null || string.IsNullOrWhiteSpace(dvt.TenDVT))
                throw new ArgumentException("Tên đơn vị tính không được để trống.");

            dvt.TenDVT = dvt.TenDVT.Trim();
            if (_dvtDal.ExistsTenDVT(dvt.TenDVT, 0))
                throw new InvalidOperationException("Đơn vị tính '" + dvt.TenDVT + "' đã tồn tại.");

            return _dvtDal.Insert(dvt);
        }

        public void CapNhatDonViTinh(DonViTinh dvt)
        {
            _auth.RequireAuthenticated();
            if (dvt == null || dvt.MaDVT <= 0)
                throw new ArgumentException("Đơn vị tính không hợp lệ.");
            if (string.IsNullOrWhiteSpace(dvt.TenDVT))
                throw new ArgumentException("Tên đơn vị tính không được để trống.");

            dvt.TenDVT = dvt.TenDVT.Trim();
            if (_dvtDal.ExistsTenDVT(dvt.TenDVT, dvt.MaDVT))
                throw new InvalidOperationException("Đơn vị tính '" + dvt.TenDVT + "' đã tồn tại.");

            _dvtDal.Update(dvt);
        }

        public void XoaMemDonViTinh(int maDVT)
        {
            _auth.RequireChuCuaHang();
            if (maDVT <= 0) throw new ArgumentException("Mã đơn vị tính không hợp lệ.");
            _dvtDal.SoftDelete(maDVT);
        }
    }
}
