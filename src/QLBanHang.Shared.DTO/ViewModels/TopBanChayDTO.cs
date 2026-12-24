namespace QLBanHang.Shared.DTO.ViewModels
{
    public class TopBanChayDTO
    {
        public string MaHang { get; set; }
        public string TenHang { get; set; }
        public string TenDVT { get; set; }
        public int TongSoLuongBan { get; set; }
        public decimal TongDoanhThu { get; set; }
        public decimal TongLoiNhuan { get; set; }

        public TopBanChayDTO()
        {
            MaHang = string.Empty;
            TenHang = string.Empty;
            TenDVT = string.Empty;
        }
    }
}
