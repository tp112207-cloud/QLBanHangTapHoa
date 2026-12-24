namespace QLBanHang.Shared.DTO.Entities
{
    public class LoaiHang
    {
        public int MaLoai { get; set; }
        public string TenLoai { get; set; }
        public string MoTa { get; set; }
        public bool TrangThai { get; set; }

        public LoaiHang()
        {
            TenLoai = string.Empty;
            TrangThai = true;
        }

        public override string ToString()
        {
            return TenLoai;
        }
    }
}
