using System.Collections.Generic;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Shared.DTO.ViewModels
{
    public class DashboardKpiDTO
    {
        public decimal DoanhThuHomNay { get; set; }
        public int SoHoaDonHomNay { get; set; }
        public int SoHangTonThap { get; set; }
        public int SoKhachNoQuaHan { get; set; }
        public List<HangHoa> HangTonThap { get; set; }
        public List<CongNoDoiTuongDTO> KhachNoQuaHan { get; set; }

        public DashboardKpiDTO()
        {
            HangTonThap = new List<HangHoa>();
            KhachNoQuaHan = new List<CongNoDoiTuongDTO>();
        }
    }
}
