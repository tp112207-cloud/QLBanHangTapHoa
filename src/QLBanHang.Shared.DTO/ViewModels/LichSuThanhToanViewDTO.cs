using System;

namespace QLBanHang.Shared.DTO.ViewModels
{
    public class LichSuThanhToanViewDTO
    {
        public long MaTT { get; set; }
        public string MaPhieuLienQuan { get; set; }
        public string LoaiDoiTuong { get; set; }
        public int? MaKH { get; set; }
        public string TenKhachHang { get; set; }
        public int? MaNCC { get; set; }
        public string TenNCC { get; set; }
        public int MaND { get; set; }
        public string TenNguoiThucHien { get; set; }
        public decimal SoTien { get; set; }
        public string LoaiGiaoDich { get; set; }
        public string GhiChu { get; set; }
        public DateTime ThoiGian { get; set; }

        public string DoiTuongHienThi
        {
            get
            {
                if (LoaiDoiTuong == "KhachHang")
                    return string.IsNullOrEmpty(TenKhachHang) ? "Khách hàng" : TenKhachHang;
                if (LoaiDoiTuong == "NhaCungCap")
                    return string.IsNullOrEmpty(TenNCC) ? "Nhà cung cấp" : TenNCC;
                return "Thu/Chi khác";
            }
        }

        public LichSuThanhToanViewDTO()
        {
            LoaiDoiTuong = string.Empty;
            TenNguoiThucHien = string.Empty;
            LoaiGiaoDich = string.Empty;
        }
    }
}
