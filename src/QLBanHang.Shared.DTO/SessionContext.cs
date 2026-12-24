using System;

namespace QLBanHang.Shared.DTO
{
    public interface IUserSession
    {
        int MaND { get; }
        string TenDangNhap { get; }
        string HoTen { get; }
        string VaiTro { get; }
        bool IsAuthenticated { get; }
        bool IsChuCuaHang { get; }
        string VaiTroHienThi { get; }
        void SetUser(int maND, string tenDangNhap, string hoTen, string vaiTro);
        void Clear();
    }

    public class UserSessionService : IUserSession
    {
        public int MaND { get; private set; }
        public string TenDangNhap { get; private set; }
        public string HoTen { get; private set; }
        public string VaiTro { get; private set; }

        public bool IsAuthenticated
        {
            get { return MaND > 0 && !string.IsNullOrEmpty(TenDangNhap); }
        }

        public bool IsChuCuaHang
        {
            get { return IsAuthenticated && string.Equals(VaiTro, "ChuCuaHang", StringComparison.OrdinalIgnoreCase); }
        }

        public string VaiTroHienThi
        {
            get
            {
                if (IsChuCuaHang) return "Chủ cửa hàng";
                if (IsAuthenticated) return "Nhân viên";
                return string.Empty;
            }
        }

        public void SetUser(int maND, string tenDangNhap, string hoTen, string vaiTro)
        {
            MaND = maND;
            TenDangNhap = tenDangNhap;
            HoTen = hoTen;
            VaiTro = vaiTro;
        }

        public void Clear()
        {
            MaND = 0;
            TenDangNhap = null;
            HoTen = null;
            VaiTro = null;
        }
    }
}
