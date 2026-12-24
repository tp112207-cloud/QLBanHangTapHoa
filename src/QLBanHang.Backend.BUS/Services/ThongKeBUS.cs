using System;
using System.Collections.Generic;
using System.Linq;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.BUS.Services
{
    public class ThongKeBUS
    {
        private readonly ThongKeDAL _dal = new ThongKeDAL();
        private readonly HoaDonDAL _hoaDonDal = new HoaDonDAL();
        private readonly HangHoaDAL _hangHoaDal = new HangHoaDAL();
        private readonly CauHinhDAL _cfgDal = new CauHinhDAL();
        private readonly AuthGuard _auth;

        public ThongKeBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        public DashboardKpiDTO LayDashboard()
        {
            _auth.RequireAuthenticated();
            string val = _cfgDal.GetGiaTri("HanNoQuaHanNgay", "30");
            int hanNo;
            if (!int.TryParse(val, out hanNo) || hanNo <= 0) hanNo = 30;
            return _dal.GetDashboardKpi(hanNo);
        }

        public List<ThongKeDoanhThuDTO> LayDoanhThuMiniDashboard(int soNgay = 7)
        {
            _auth.RequireAuthenticated();
            if (soNgay < 1) soNgay = 7;
            if (soNgay > 31) soNgay = 31;

            DateTime today = DateTime.Today;
            DateTime start = today.AddDays(-(soNgay - 1));
            List<HoaDonSummaryDTO> list = _hoaDonDal.GetHoaDonList(start, today, null, null, "Hiệu lực", string.Empty);

            Dictionary<DateTime, ThongKeDoanhThuDTO> map = new Dictionary<DateTime, ThongKeDoanhThuDTO>();
            for (int i = 0; i < soNgay; i++)
            {
                DateTime d = start.AddDays(i);
                map[d] = new ThongKeDoanhThuDTO
                {
                    NhanThoiGian = d.ToString("dd/MM"),
                    SoHoaDon = 0,
                    DoanhThu = 0m
                };
            }

            foreach (HoaDonSummaryDTO hd in list)
            {
                DateTime key = hd.NgayLap.Date;
                if (map.TryGetValue(key, out ThongKeDoanhThuDTO slot))
                {
                    slot.SoHoaDon += 1;
                    slot.DoanhThu += hd.TongThanhToan;
                }
            }

            return map.OrderBy(k => k.Key).Select(k => k.Value).ToList();
        }

        public List<ThongKeDoanhThuDTO> ThongKeDoanhThuLoiNhuan(DateTime tuNgay, DateTime denNgay, string cheDoNhom)
        {
            _auth.RequireChuCuaHang();
            if (tuNgay.Date > denNgay.Date)
                throw new ArgumentException("Từ ngày không được lớn hơn Đến ngày.");
            return _dal.GetThongKeDoanhThuLoiNhuan(tuNgay, denNgay, cheDoNhom);
        }

        public List<TopBanChayDTO> LayTopHangBanChay(DateTime tuNgay, DateTime denNgay, int topN)
        {
            _auth.RequireChuCuaHang();
            if (tuNgay.Date > denNgay.Date)
                throw new ArgumentException("Từ ngày không được lớn hơn Đến ngày.");
            return _dal.GetTopHangBanChay(tuNgay, denNgay, topN > 0 ? topN : 10);
        }

        public List<HangHoa> LayDanhSachHangTonThap()
        {
            _auth.RequireChuCuaHang();
            return _hangHoaDal.GetHangTonThap();
        }
    }
}
