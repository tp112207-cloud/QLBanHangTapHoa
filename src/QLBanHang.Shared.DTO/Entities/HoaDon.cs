using System;

namespace QLBanHang.Shared.DTO.Entities
{
    public class HoaDon
    {
        public string SoHD { get; set; }
        public DateTime NgayLap { get; set; }
        public int MaND { get; set; }
        public int? MaKH { get; set; }
        public decimal TongTienHang { get; set; }
        public decimal ChietKhau { get; set; }
        public decimal TongThanhToan { get; set; }
        public decimal SoTienDaTra { get; set; }
        public string TrangThai { get; set; }
        public string GhiChu { get; set; }

        public HoaDon()
        {
            SoHD = string.Empty;
            NgayLap = DateTime.Now;
            TrangThai = "Hiệu lực";
        }
    }
}
