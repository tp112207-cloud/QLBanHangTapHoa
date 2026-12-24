using System;
using System.Collections.Generic;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.BUS.Services
{
    public class HangHoaBUS
    {
        private readonly HangHoaDAL _dal = new HangHoaDAL();
        private readonly AuthGuard _auth;

        public HangHoaBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        public List<HangHoa> LayDanhSach(bool? chiHoatDong, string keyword, int? maLoai)
        {
            _auth.RequireAuthenticated();
            return _dal.GetAll(chiHoatDong, keyword, maLoai);
        }

        public HangHoa LayTheoMaHang(string maHang)
        {
            _auth.RequireAuthenticated();
            return _dal.GetByMaHang(maHang);
        }

        public HangHoa TimTheoMaVachHoacMaHang(string code)
        {
            _auth.RequireAuthenticated();
            if (string.IsNullOrWhiteSpace(code)) return null;
            return _dal.GetByMaVachOrMaHang(code.Trim());
        }

        public List<HangHoa> TimKiemNhanhPOS(string keyword, int maxRows)
        {
            _auth.RequireAuthenticated();
            return _dal.SearchPos(keyword, maxRows > 0 ? maxRows : 20);
        }

        public void Them(HangHoa hh)
        {
            _auth.RequireAuthenticated();
            ValidateHangHoa(hh);

            if (_dal.ExistsMaHang(hh.MaHang))
                throw new InvalidOperationException("Mã hàng '" + hh.MaHang + "' đã tồn tại.");

            if (!string.IsNullOrWhiteSpace(hh.MaVach) && _dal.ExistsMaVach(hh.MaVach, string.Empty))
                throw new InvalidOperationException("Mã vạch '" + hh.MaVach + "' đã được gán cho mặt hàng khác.");

            _dal.Insert(hh);
        }

        public void CapNhat(HangHoa hh)
        {
            _auth.RequireAuthenticated();
            ValidateHangHoa(hh);

            if (!string.IsNullOrWhiteSpace(hh.MaVach) && _dal.ExistsMaVach(hh.MaVach, hh.MaHang))
                throw new InvalidOperationException("Mã vạch '" + hh.MaVach + "' đã được gán cho mặt hàng khác.");

            _dal.Update(hh);
        }

        public void XoaMem(string maHang)
        {
            _auth.RequireChuCuaHang();
            if (string.IsNullOrWhiteSpace(maHang))
                throw new ArgumentException("Mã hàng không hợp lệ.");
            _dal.SoftDelete(maHang.Trim());
        }

        public List<HangHoa> LayHangTonThap()
        {
            _auth.RequireAuthenticated();
            return _dal.GetHangTonThap();
        }

        private static void ValidateHangHoa(HangHoa hh)
        {
            if (hh == null) throw new ArgumentNullException(nameof(hh));
            if (string.IsNullOrWhiteSpace(hh.MaHang))
                throw new ArgumentException("Mã hàng không được để trống.");
            if (string.IsNullOrWhiteSpace(hh.TenHang))
                throw new ArgumentException("Tên hàng không được để trống.");
            if (hh.MaLoai <= 0)
                throw new ArgumentException("Vui lòng chọn loại hàng.");
            if (hh.MaDVT <= 0)
                throw new ArgumentException("Vui lòng chọn đơn vị tính.");
            if (hh.GiaNhap < 0)
                throw new ArgumentException("Giá nhập phải lớn hơn hoặc bằng 0.");
            if (hh.GiaBan < 0)
                throw new ArgumentException("Giá bán phải lớn hơn hoặc bằng 0.");
            if (hh.SoLuongTon < 0)
                throw new ArgumentException("Số lượng tồn phải lớn hơn hoặc bằng 0.");
            if (hh.TonToiThieu < 0)
                throw new ArgumentException("Tồn tối thiểu phải lớn hơn hoặc bằng 0.");

            hh.MaHang = hh.MaHang.Trim().ToUpper();
            hh.MaVach = string.IsNullOrWhiteSpace(hh.MaVach) ? null : hh.MaVach.Trim();
            hh.TenHang = hh.TenHang.Trim();
        }
    }
}
