using System;

namespace QLBanHang.Shared.DTO.Entities
{
    public class LichSuThanhToan
    {
        public long MaTT { get; set; }
        public string MaPhieuLienQuan { get; set; }
        public string LoaiDoiTuong { get; set; }
        public int? MaKH { get; set; }
        public int? MaNCC { get; set; }
        public int MaND { get; set; }
        public decimal SoTien { get; set; }
        public string LoaiGiaoDich { get; set; }
        public string GhiChu { get; set; }
        public DateTime ThoiGian { get; set; }

        public LichSuThanhToan()
        {
            LoaiDoiTuong = "KhachHang";
            LoaiGiaoDich = "Thu";
            ThoiGian = DateTime.Now;
        }
    }
}
