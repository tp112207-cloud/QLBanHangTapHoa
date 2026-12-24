using System;

namespace QLBanHang.Shared.DTO.ViewModels
{
    public class LichSuDangNhapViewDTO
    {
        public long MaLS { get; set; }
        public int MaND { get; set; }
        public string TenDangNhap { get; set; }
        public string HoTen { get; set; }
        public string VaiTro { get; set; }
        public string DiaChiIP { get; set; }
        public string TenThietBi { get; set; }
        public DateTime ThoiGian { get; set; }

        public LichSuDangNhapViewDTO()
        {
            TenDangNhap = string.Empty;
            HoTen = string.Empty;
            VaiTro = string.Empty;
        }
    }
}
