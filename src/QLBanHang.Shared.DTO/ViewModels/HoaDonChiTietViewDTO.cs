using System.Collections.Generic;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Shared.DTO.ViewModels
{
    public class HoaDonChiTietViewDTO
    {
        public HoaDonSummaryDTO Header { get; set; }
        public List<ChiTietHoaDon> Items { get; set; }

        public HoaDonChiTietViewDTO()
        {
            Header = new HoaDonSummaryDTO();
            Items = new List<ChiTietHoaDon>();
        }
    }
}
