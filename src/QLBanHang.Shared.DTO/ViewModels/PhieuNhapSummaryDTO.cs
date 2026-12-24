using System;

namespace QLBanHang.Shared.DTO.ViewModels
{
    public class PhieuNhapSummaryDTO
    {
        public string MaPN { get; set; }
        public DateTime NgayNhap { get; set; }
        public int MaNCC { get; set; }
        public string TenNCC { get; set; }
        public int MaND { get; set; }
        public string TenNguoiLap { get; set; }
        public decimal TongTien { get; set; }
        public decimal SoTienDaTra { get; set; }
        public string TrangThai { get; set; }
        public string GhiChu { get; set; }

        public decimal ConNo
        {
            get
            {
                decimal no = TongTien - SoTienDaTra;
                return no > 0 ? no : 0;
            }
        }

        public PhieuNhapSummaryDTO()
        {
            MaPN = string.Empty;
            TenNCC = string.Empty;
            TenNguoiLap = string.Empty;
            TrangThai = "Hiệu lực";
        }
    }
}
