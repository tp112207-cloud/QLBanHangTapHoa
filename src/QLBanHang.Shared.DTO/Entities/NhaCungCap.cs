namespace QLBanHang.Shared.DTO.Entities
{
    public class NhaCungCap
    {
        public int MaNCC { get; set; }
        public string TenNCC { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChi { get; set; }
        public string GhiChu { get; set; }
        public decimal CongNo { get; set; }
        public bool TrangThai { get; set; }

        public NhaCungCap()
        {
            TenNCC = string.Empty;
            TrangThai = true;
        }
    }
}
