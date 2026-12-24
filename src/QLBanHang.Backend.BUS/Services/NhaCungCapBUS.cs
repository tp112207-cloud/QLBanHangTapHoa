using System;
using System.Collections.Generic;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.BUS.Services
{
    public class NhaCungCapBUS
    {
        private readonly NhaCungCapDAL _dal = new NhaCungCapDAL();
        private readonly AuthGuard _auth;

        public NhaCungCapBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        public List<NhaCungCap> LayDanhSach(bool? chiHoatDong, string keyword)
        {
            _auth.RequireAuthenticated();
            return _dal.GetAll(chiHoatDong, keyword);
        }

        public int Them(NhaCungCap ncc)
        {
            _auth.RequireAuthenticated();
            Validate(ncc);
            return _dal.Insert(ncc);
        }

        public void CapNhat(NhaCungCap ncc)
        {
            _auth.RequireAuthenticated();
            if (ncc == null || ncc.MaNCC <= 0) throw new ArgumentException("Nhà cung cấp không hợp lệ.");
            Validate(ncc);
            _dal.Update(ncc);
        }

        public void XoaMem(int maNCC)
        {
            _auth.RequireChuCuaHang();
            if (maNCC <= 0) throw new ArgumentException("Mã nhà cung cấp không hợp lệ.");
            _dal.SoftDelete(maNCC);
        }

        private static void Validate(NhaCungCap ncc)
        {
            if (ncc == null) throw new ArgumentNullException(nameof(ncc));
            if (string.IsNullOrWhiteSpace(ncc.TenNCC))
                throw new ArgumentException("Tên nhà cung cấp không được để trống.");
            ncc.TenNCC = ncc.TenNCC.Trim();
            ncc.SoDienThoai = string.IsNullOrWhiteSpace(ncc.SoDienThoai) ? null : ncc.SoDienThoai.Trim();
            ncc.DiaChi = string.IsNullOrWhiteSpace(ncc.DiaChi) ? null : ncc.DiaChi.Trim();
            ncc.GhiChu = string.IsNullOrWhiteSpace(ncc.GhiChu) ? null : ncc.GhiChu.Trim();
        }
    }
}
