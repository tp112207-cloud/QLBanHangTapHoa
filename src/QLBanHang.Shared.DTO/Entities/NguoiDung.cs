using System;

namespace QLBanHang.Shared.DTO.Entities
{
    public class NguoiDung
    {
        public int MaND { get; set; }
        public string TenDangNhap { get; set; }
        public string MatKhauHash { get; set; }
        public string Salt { get; set; }
        public string HoTen { get; set; }
        public string VaiTro { get; set; }
        public DateTime NgayTao { get; set; }
        public bool TrangThai { get; set; }
        public int SoLanSai { get; set; }

        public NguoiDung()
        {
            TenDangNhap = string.Empty;
            MatKhauHash = string.Empty;
            Salt = string.Empty;
            HoTen = string.Empty;
            VaiTro = "NhanVien";
            NgayTao = DateTime.Now;
            TrangThai = true;
        }
    }
}
