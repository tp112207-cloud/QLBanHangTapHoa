namespace QLBanHang.Shared.DTO.Entities
{
    public class DonViTinh
    {
        public int MaDVT { get; set; }
        public string TenDVT { get; set; }
        public bool TrangThai { get; set; }

        public DonViTinh()
        {
            TenDVT = string.Empty;
            TrangThai = true;
        }

        public override string ToString()
        {
            return TenDVT;
        }
    }
}
