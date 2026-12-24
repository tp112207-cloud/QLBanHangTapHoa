namespace QLBanHang.Shared.DTO.Entities
{
    public class HangHoa
    {
        public string MaHang { get; set; }
        public string MaVach { get; set; }
        public string TenHang { get; set; }
        public int MaLoai { get; set; }
        public int MaDVT { get; set; }
        public decimal GiaNhap { get; set; }
        public decimal GiaBan { get; set; }
        public int SoLuongTon { get; set; }
        public int TonToiThieu { get; set; }
        public bool TrangThai { get; set; }

        // Display fields joined from LoaiHang & DonViTinh
        public string TenLoai { get; set; }
        public string TenDVT { get; set; }

        public HangHoa()
        {
            MaHang = string.Empty;
            TenHang = string.Empty;
            TonToiThieu = 5;
            TrangThai = true;
        }
    }
}
