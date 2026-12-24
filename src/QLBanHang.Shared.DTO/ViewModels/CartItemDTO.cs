namespace QLBanHang.Shared.DTO.ViewModels
{
    public class CartItemDTO
    {
        public string MaHang { get; set; }
        public string MaVach { get; set; }
        public string TenHang { get; set; }
        public string TenDVT { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public decimal GiaVon { get; set; }
        public int SoLuongTon { get; set; }
        public bool CapNhatGiaNhapMoi { get; set; }

        // POS Unit Conversion (Lẻ <-> Thùng)
        public string TenDVTGoc { get; set; }
        public decimal DonGiaGoc { get; set; }
        public string TenDonViLon { get; set; }
        public int HeSoQuyDoi { get; set; }
        public bool DangChonDonViLon { get; set; }
        public int SoLuongChon { get; set; }

        public bool CoQuyDoi
        {
            get { return HeSoQuyDoi > 1 && !string.IsNullOrEmpty(TenDonViLon); }
        }

        public string TenDVTHienThi
        {
            get
            {
                string baseUnit = !string.IsNullOrEmpty(TenDVTGoc) ? TenDVTGoc : TenDVT;
                if (CoQuyDoi)
                {
                    return DangChonDonViLon
                        ? (TenDonViLon + " (x" + HeSoQuyDoi + ") ⇄")
                        : (baseUnit + " ⇄");
                }
                return baseUnit;
            }
        }

        public decimal DonGiaHienThi
        {
            get
            {
                decimal basePrice = DonGiaGoc > 0m ? DonGiaGoc : DonGia;
                if (CoQuyDoi && DangChonDonViLon)
                {
                    return basePrice * HeSoQuyDoi;
                }
                return basePrice;
            }
        }

        public decimal ThanhTien
        {
            get { return SoLuong * DonGia; }
        }

        public void SyncPosUnit()
        {
            if (string.IsNullOrEmpty(TenDVTGoc)) TenDVTGoc = TenDVT;
            if (DonGiaGoc <= 0m && DonGia > 0m) DonGiaGoc = DonGia;
            if (SoLuongChon <= 0) SoLuongChon = 1;

            if (CoQuyDoi && DangChonDonViLon)
            {
                SoLuong = SoLuongChon * HeSoQuyDoi;
            }
            else
            {
                SoLuong = SoLuongChon;
            }
            DonGia = DonGiaGoc;
            TenDVT = TenDVTGoc;
        }

        public CartItemDTO()
        {
            MaHang = string.Empty;
            TenHang = string.Empty;
            TenDVT = string.Empty;
            TenDVTGoc = string.Empty;
            TenDonViLon = string.Empty;
            SoLuong = 1;
            SoLuongChon = 1;
            HeSoQuyDoi = 1;
            CapNhatGiaNhapMoi = true;
        }
    }
}
