namespace QLBanHang.Shared.DTO.ViewModels
{
    public class ThongKeDoanhThuDTO
    {
        public string NhanThoiGian { get; set; }
        public int SoHoaDon { get; set; }
        public decimal DoanhThu { get; set; }
        public decimal TienVon { get; set; }
        public decimal ChietKhau { get; set; }
        public decimal LoiNhuanGop { get; set; }

        public ThongKeDoanhThuDTO()
        {
            NhanThoiGian = string.Empty;
        }
    }
}
