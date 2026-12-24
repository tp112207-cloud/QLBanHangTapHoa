using System;

namespace QLBanHang.Shared.DTO.Entities
{
    public class PhieuNhap
    {
        public string MaPN { get; set; }
        public DateTime NgayNhap { get; set; }
        public int MaNCC { get; set; }
        public int MaND { get; set; }
        public decimal TongTien { get; set; }
        public decimal SoTienDaTra { get; set; }
        public string TrangThai { get; set; }
        public string GhiChu { get; set; }

        public PhieuNhap()
        {
            MaPN = string.Empty;
            NgayNhap = DateTime.Now;
            TrangThai = "Hiệu lực";
        }
    }
}
