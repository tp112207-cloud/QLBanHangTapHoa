using System;

namespace QLBanHang.Shared.DTO.Entities
{
    public class LichSuDangNhap
    {
        public long MaLS { get; set; }
        public int MaND { get; set; }
        public string DiaChiIP { get; set; }
        public string TenThietBi { get; set; }
        public DateTime ThoiGian { get; set; }

        public LichSuDangNhap()
        {
            ThoiGian = DateTime.Now;
        }
    }
}
