using System;

namespace QLBanHang.Shared.DTO.ViewModels
{
    public class CongNoDoiTuongDTO
    {
        public string LoaiDoiTuong { get; set; } // "KhachHang" or "NhaCungCap"
        public int MaDoiTuong { get; set; }
        public string TenDoiTuong { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChi { get; set; }
        public decimal CongNo { get; set; }
        public DateTime? NgayNoCuNhat { get; set; }
        public int SoNgayNo { get; set; }
        public bool QuaHan { get; set; }

        public string TrangThaiNo
        {
            get
            {
                if (CongNo <= 0) return "Đã thanh toán";
                return QuaHan ? "Quá hạn (" + SoNgayNo + " ngày)" : "Trong hạn (" + SoNgayNo + " ngày)";
            }
        }

        public CongNoDoiTuongDTO()
        {
            LoaiDoiTuong = "KhachHang";
            TenDoiTuong = string.Empty;
        }
    }
}
