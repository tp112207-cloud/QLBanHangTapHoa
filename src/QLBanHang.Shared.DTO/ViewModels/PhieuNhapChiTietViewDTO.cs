using System.Collections.Generic;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Shared.DTO.ViewModels
{
    public class PhieuNhapChiTietViewDTO
    {
        public PhieuNhapSummaryDTO Header { get; set; }
        public List<ChiTietPhieuNhap> Items { get; set; }

        public PhieuNhapChiTietViewDTO()
        {
            Header = new PhieuNhapSummaryDTO();
            Items = new List<ChiTietPhieuNhap>();
        }
    }
}
