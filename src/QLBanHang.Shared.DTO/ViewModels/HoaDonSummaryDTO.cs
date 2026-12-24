using System;

namespace QLBanHang.Shared.DTO.ViewModels
{
    public class HoaDonSummaryDTO
    {
        public string SoHD { get; set; }
        public DateTime NgayLap { get; set; }
        public int MaND { get; set; }
        public string TenNguoiLap { get; set; }
        public int? MaKH { get; set; }
        public string TenKhachHang { get; set; }
        public string SDTKhachHang { get; set; }
        public decimal TongTienHang { get; set; }
        public decimal ChietKhau { get; set; }
        public decimal TongThanhToan { get; set; }
        public decimal SoTienDaTra { get; set; }
        public string TrangThai { get; set; }
        public string GhiChu { get; set; }

        public decimal ConNo
        {
            get
            {
                decimal no = TongThanhToan - SoTienDaTra;
                return no > 0 ? no : 0;
            }
        }

        public HoaDonSummaryDTO()
        {
            SoHD = string.Empty;
            TenNguoiLap = string.Empty;
            TenKhachHang = "Khách lẻ";
            TrangThai = "Hiệu lực";
        }
    }
}
