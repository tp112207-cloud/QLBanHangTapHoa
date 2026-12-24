using System;
using System.Collections.Generic;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.BUS.Services
{
    public class CongNoBUS
    {
        private readonly CongNoThanhToanDAL _dal = new CongNoThanhToanDAL();
        private readonly CauHinhDAL _cfgDal = new CauHinhDAL();
        private readonly AuthGuard _auth;

        public CongNoBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        private int LayHanNoQuaHanNgay()
        {
            string val = _cfgDal.GetGiaTri("HanNoQuaHanNgay", "30");
            int days;
            if (!int.TryParse(val, out days) || days <= 0) days = 30;
            return days;
        }

        public List<CongNoDoiTuongDTO> LayCongNoKhachHang(bool chiConNo, string keyword)
        {
            _auth.RequireChuCuaHang();
            return _dal.GetCongNoKhachHang(LayHanNoQuaHanNgay(), chiConNo, keyword);
        }

        public List<CongNoDoiTuongDTO> LayCongNoNhaCungCap(bool chiConNo, string keyword)
        {
            _auth.RequireChuCuaHang();
            return _dal.GetCongNoNhaCungCap(LayHanNoQuaHanNgay(), chiConNo, keyword);
        }

        public List<CongNoPhieuItemDTO> LayChiTietNoKhachHang(int maKH)
        {
            _auth.RequireChuCuaHang();
            return _dal.GetChiTietNoKhachHang(maKH, LayHanNoQuaHanNgay());
        }

        public List<CongNoPhieuItemDTO> LayChiTietNoNhaCungCap(int maNCC)
        {
            _auth.RequireChuCuaHang();
            return _dal.GetChiTietNoNhaCungCap(maNCC, LayHanNoQuaHanNgay());
        }

        public void ThuNoKhachHang(int maKH, decimal soTien, string ghiChu)
        {
            _auth.RequireChuCuaHang();
            if (maKH <= 0) throw new ArgumentException("Khách hàng không hợp lệ.");
            if (soTien <= 0m) throw new ArgumentException("Số tiền thu phải lớn hơn 0.");
            _dal.ThanhToanNoKhachHangTransaction(maKH, soTien, _auth.Session.MaND, ghiChu);
        }

        public void TraNoNhaCungCap(int maNCC, decimal soTien, string ghiChu)
        {
            _auth.RequireChuCuaHang();
            if (maNCC <= 0) throw new ArgumentException("Nhà cung cấp không hợp lệ.");
            if (soTien <= 0m) throw new ArgumentException("Số tiền trả phải lớn hơn 0.");
            _dal.ThanhToanNoNhaCungCapTransaction(maNCC, soTien, _auth.Session.MaND, ghiChu);
        }

        public void GhiNhanThuChiKhac(string loaiGiaoDich, decimal soTien, string maPhieuLienQuan, string ghiChu)
        {
            _auth.RequireChuCuaHang();
            if (loaiGiaoDich != "Thu" && loaiGiaoDich != "Chi")
                throw new ArgumentException("Loại giao dịch phải là 'Thu' hoặc 'Chi'.");
            if (soTien <= 0m)
                throw new ArgumentException("Số tiền phải lớn hơn 0.");
            if (string.IsNullOrWhiteSpace(ghiChu))
                throw new ArgumentException("Vui lòng nhập nội dung / ghi chú cho khoản Thu/Chi.");

            LichSuThanhToan item = new LichSuThanhToan
            {
                MaPhieuLienQuan = string.IsNullOrWhiteSpace(maPhieuLienQuan) ? null : maPhieuLienQuan.Trim(),
                LoaiDoiTuong = "Khac",
                MaND = _auth.Session.MaND,
                SoTien = soTien,
                LoaiGiaoDich = loaiGiaoDich,
                GhiChu = ghiChu.Trim()
            };
            _dal.InsertThuChiKhac(item);
        }

        public List<LichSuThanhToanViewDTO> LayLichSuThanhToan(
            DateTime tuNgay, DateTime denNgay, string loaiDoiTuong, string loaiGiaoDich, string keyword)
        {
            _auth.RequireChuCuaHang();
            return _dal.GetLichSuThanhToan(tuNgay, denNgay, loaiDoiTuong, loaiGiaoDich, keyword);
        }
    }
}
