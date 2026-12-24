namespace QLBanHang.Shared.DTO.Entities
{
    public class ChiTietPhieuNhap
    {
        public string MaPN { get; set; }
        public string MaHang { get; set; }
        public int SoLuong { get; set; }
        public decimal GiaNhap { get; set; }
        public decimal ThanhTien { get; set; }

        // Display fields joined from HangHoa & DonViTinh
        public string TenHang { get; set; }
        public string TenDVT { get; set; }

        public ChiTietPhieuNhap()
        {
            MaPN = string.Empty;
            MaHang = string.Empty;
        }
    }
}
