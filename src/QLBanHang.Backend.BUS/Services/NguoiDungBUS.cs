using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.BUS.Services
{
    public class NguoiDungBUS
    {
        private readonly NguoiDungDAL _dal = new NguoiDungDAL();
        private readonly AuthGuard _auth;

        public NguoiDungBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        public NguoiDung DangNhap(string tenDangNhap, string matKhau)
        {
            return DangNhap(tenDangNhap, matKhau, LayDiaChiIPv4CucBo(), Environment.MachineName);
        }

        public NguoiDung DangNhap(string tenDangNhap, string matKhau, string diaChiIp, string tenThietBi)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
                throw new ArgumentException("Vui lòng nhập tên đăng nhập.");
            if (string.IsNullOrEmpty(matKhau))
                throw new ArgumentException("Vui lòng nhập mật khẩu.");

            NguoiDung user = _dal.GetByTenDangNhap(tenDangNhap.Trim());
            if (user == null)
            {
                throw new InvalidOperationException("Tên đăng nhập hoặc mật khẩu không chính xác.");
            }

            if (!user.TrangThai)
            {
                throw new InvalidOperationException("Tài khoản này đang bị khóa. Vui lòng liên hệ Chủ cửa hàng để mở khóa.");
            }

            if (!PasswordHelper.VerifyPassword(matKhau, user.Salt, user.MatKhauHash))
            {
                int soLanSaiMoi = user.SoLanSai + 1;
                bool conHoatDong = soLanSaiMoi < 5;
                _dal.UpdateLoginFailCount(user.MaND, soLanSaiMoi, conHoatDong);

                if (!conHoatDong)
                {
                    throw new InvalidOperationException("Bạn đã nhập sai mật khẩu 5 lần liên tiếp. Tài khoản đã bị tự động khóa!");
                }
                int conLai = 5 - soLanSaiMoi;
                throw new InvalidOperationException(
                    string.Format("Mật khẩu không chính xác. Bạn còn {0} lần thử trước khi tài khoản bị khóa.", conLai));
            }

            _dal.ResetLoginFailCount(user.MaND);
            _auth.Session.SetUser(user.MaND, user.TenDangNhap, user.HoTen, user.VaiTro);

            string safeIp = string.IsNullOrWhiteSpace(diaChiIp) ? "127.0.0.1" : diaChiIp.Trim();
            if (safeIp.Length > 45) safeIp = safeIp.Substring(0, 45);
            string safeDevice = string.IsNullOrWhiteSpace(tenThietBi) ? "Web Browser" : tenThietBi.Trim();
            if (safeDevice.Length > 100) safeDevice = safeDevice.Substring(0, 100);

            LichSuDangNhap ls = new LichSuDangNhap
            {
                MaND = user.MaND,
                DiaChiIP = safeIp,
                TenThietBi = safeDevice
            };
            _dal.InsertLichSuDangNhap(ls);

            user.SoLanSai = 0;
            return user;
        }

        public void DangXuat()
        {
            _auth.Session.Clear();
        }

        public void DoiMatKhauCaNhan(string matKhauCu, string matKhauMoi, string xacNhanMatKhau)
        {
            _auth.RequireAuthenticated();
            if (string.IsNullOrEmpty(matKhauCu))
                throw new ArgumentException("Vui lòng nhập mật khẩu hiện tại.");
            if (string.IsNullOrEmpty(matKhauMoi) || matKhauMoi.Length < 4)
                throw new ArgumentException("Mật khẩu mới phải có ít nhất 4 ký tự.");
            if (!string.Equals(matKhauMoi, xacNhanMatKhau, StringComparison.Ordinal))
                throw new ArgumentException("Xác nhận mật khẩu mới không khớp.");

            NguoiDung user = _dal.GetById(_auth.Session.MaND);
            if (user == null)
                throw new InvalidOperationException("Không tìm thấy thông tin tài khoản hiện tại.");

            if (!PasswordHelper.VerifyPassword(matKhauCu, user.Salt, user.MatKhauHash))
                throw new InvalidOperationException("Mật khẩu hiện tại không đúng.");

            string newSalt = PasswordHelper.GenerateSalt();
            string newHash = PasswordHelper.ComputeSha256Hash(matKhauMoi, newSalt);
            _dal.UpdatePassword(user.MaND, newHash, newSalt);
        }

        public List<NguoiDung> LayDanhSach(string keyword)
        {
            _auth.RequireChuCuaHang();
            return _dal.GetAll(keyword);
        }

        public int ThemNguoiDung(NguoiDung nd, string matKhau)
        {
            _auth.RequireChuCuaHang();
            if (nd == null) throw new ArgumentNullException(nameof(nd));
            if (string.IsNullOrWhiteSpace(nd.TenDangNhap))
                throw new ArgumentException("Tên đăng nhập không được để trống.");
            if (string.IsNullOrWhiteSpace(nd.HoTen))
                throw new ArgumentException("Họ tên không được để trống.");
            if (string.IsNullOrEmpty(matKhau) || matKhau.Length < 4)
                throw new ArgumentException("Mật khẩu khởi tạo phải có ít nhất 4 ký tự.");
            if (nd.VaiTro != "ChuCuaHang" && nd.VaiTro != "NhanVien")
                throw new ArgumentException("Vai trò phải là ChuCuaHang hoặc NhanVien.");

            string tenDN = nd.TenDangNhap.Trim();
            if (_dal.ExistsTenDangNhap(tenDN, 0))
                throw new InvalidOperationException("Tên đăng nhập '" + tenDN + "' đã tồn tại.");

            string salt = PasswordHelper.GenerateSalt();
            string hash = PasswordHelper.ComputeSha256Hash(matKhau, salt);

            nd.TenDangNhap = tenDN;
            nd.HoTen = nd.HoTen.Trim();
            nd.Salt = salt;
            nd.MatKhauHash = hash;
            return _dal.Insert(nd);
        }

        public void CapNhatNguoiDung(NguoiDung nd)
        {
            _auth.RequireChuCuaHang();
            if (nd == null || nd.MaND <= 0) throw new ArgumentException("Người dùng không hợp lệ.");
            if (string.IsNullOrWhiteSpace(nd.HoTen))
                throw new ArgumentException("Họ tên không được để trống.");
            if (nd.VaiTro != "ChuCuaHang" && nd.VaiTro != "NhanVien")
                throw new ArgumentException("Vai trò không hợp lệ.");

            if (nd.MaND == _auth.Session.MaND && !nd.TrangThai)
                throw new InvalidOperationException("Không thể tự khóa tài khoản đang đăng nhập.");
            if (nd.MaND == _auth.Session.MaND && nd.VaiTro != "ChuCuaHang")
                throw new InvalidOperationException("Không thể tự hạ quyền tài khoản đang đăng nhập.");

            nd.HoTen = nd.HoTen.Trim();
            _dal.Update(nd);
        }

        public void KhoaMoKhoa(int maND, bool trangThai)
        {
            _auth.RequireChuCuaHang();
            if (maND == _auth.Session.MaND && !trangThai)
                throw new InvalidOperationException("Không thể tự khóa tài khoản đang đăng nhập.");

            _dal.UpdateTrangThai(maND, trangThai);
        }

        public void DatLaiMatKhau(int maND, string matKhauMoi)
        {
            _auth.RequireChuCuaHang();
            if (string.IsNullOrEmpty(matKhauMoi) || matKhauMoi.Length < 4)
                throw new ArgumentException("Mật khẩu mới phải có ít nhất 4 ký tự.");

            string newSalt = PasswordHelper.GenerateSalt();
            string newHash = PasswordHelper.ComputeSha256Hash(matKhauMoi, newSalt);
            _dal.UpdatePassword(maND, newHash, newSalt);
        }

        public List<LichSuDangNhapViewDTO> LayLichSuDangNhap(DateTime tuNgay, DateTime denNgay, int? maND)
        {
            _auth.RequireChuCuaHang();
            return _dal.GetLichSuDangNhap(tuNgay, denNgay, maND);
        }

        private static string LayDiaChiIPv4CucBo()
        {
            try
            {
                IPHostEntry host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (IPAddress ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                    {
                        return ip.ToString();
                    }
                }
            }
            catch
            {
            }
            return "127.0.0.1";
        }
    }
}
