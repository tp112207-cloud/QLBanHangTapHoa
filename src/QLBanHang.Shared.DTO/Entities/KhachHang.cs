namespace QLBanHang.Shared.DTO.Entities
{
    public class KhachHang
    {
        public int MaKH { get; set; }
        public string HoTen { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChi { get; set; }
        public string GhiChu { get; set; }
        public decimal CongNo { get; set; }
        public bool TrangThai { get; set; }

        public KhachHang()
        {
            HoTen = string.Empty;
            TrangThai = true;
        }

        public string TenHienThi
        {
            get
            {
                if (!string.IsNullOrEmpty(SoDienThoai))
                    return HoTen + " (" + SoDienThoai + ")";
                return HoTen;
            }
        }
    }
}
