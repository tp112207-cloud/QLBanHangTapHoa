namespace QLBanHang.Shared.DTO.Entities
{
    public class ChiTietHoaDon
    {
        public string SoHD { get; set; }
        public string MaHang { get; set; }
        public int SoLuong { get; set; }
        public decimal GiaBan { get; set; }
        public decimal GiaVon { get; set; }
        public decimal ThanhTien { get; set; }

        // Display fields joined from HangHoa & DonViTinh
        public string TenHang { get; set; }
        public string TenDVT { get; set; }

        public ChiTietHoaDon()
        {
            SoHD = string.Empty;
            MaHang = string.Empty;
        }
    }
}
