namespace QLBanHang.Shared.DTO.ViewModels
{
    public class UnitConversionDTO
    {
        public string MaHang { get; set; }
        public string TenDonViLon { get; set; }
        public int HeSoQuyDoi { get; set; }

        public UnitConversionDTO()
        {
            MaHang = string.Empty;
            TenDonViLon = string.Empty;
            HeSoQuyDoi = 1;
        }
    }
}
