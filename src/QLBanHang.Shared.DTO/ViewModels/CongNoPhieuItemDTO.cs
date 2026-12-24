using System;

namespace QLBanHang.Shared.DTO.ViewModels
{
    public class CongNoPhieuItemDTO
    {
        public string MaPhieu { get; set; }
        public DateTime NgayPhieu { get; set; }
        public decimal TongTien { get; set; }
        public decimal DaTra { get; set; }
        public decimal ConNo { get; set; }
        public int SoNgayNo { get; set; }
        public bool QuaHan { get; set; }
        public string GhiChu { get; set; }

        public CongNoPhieuItemDTO()
        {
            MaPhieu = string.Empty;
        }
    }
}
