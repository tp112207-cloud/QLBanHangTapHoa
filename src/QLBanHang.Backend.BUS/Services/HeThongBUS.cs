using System;
using System.Collections.Generic;
using System.IO;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;

namespace QLBanHang.Backend.BUS.Services
{
    public class HeThongBUS
    {
        private readonly CauHinhDAL _cfgDal = new CauHinhDAL();
        private readonly BackupDAL _backupDal = new BackupDAL();
        private readonly AuthGuard _auth;

        public HeThongBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        public Dictionary<string, string> LayCauHinhInHoaDon()
        {
            _auth.RequireAuthenticated();
            Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            List<CauHinhHeThong> list = _cfgDal.GetAll();
            foreach (CauHinhHeThong item in list)
            {
                dict[item.KhoaCauHinh] = item.GiaTri;
            }
            if (!dict.ContainsKey("TenCuaHang")) dict["TenCuaHang"] = "Tạp Hóa Thanh Trúc";
            if (!dict.ContainsKey("DiaChiCuaHang")) dict["DiaChiCuaHang"] = "Cần Thơ";
            if (!dict.ContainsKey("KhoGiayMacDinh")) dict["KhoGiayMacDinh"] = "K80";
            if (!dict.ContainsKey("HanNoQuaHanNgay")) dict["HanNoQuaHanNgay"] = "30";
            if (!dict.ContainsKey("GiaoDienCheDo")) dict["GiaoDienCheDo"] = "Light";
            if (!dict.ContainsKey("AmThanhBatTat")) dict["AmThanhBatTat"] = "1";
            if (!dict.ContainsKey("NganHangMa")) dict["NganHangMa"] = string.Empty;
            if (!dict.ContainsKey("SoTaiKhoan")) dict["SoTaiKhoan"] = string.Empty;
            if (!dict.ContainsKey("ChuTaiKhoan")) dict["ChuTaiKhoan"] = string.Empty;

            if (dict.ContainsKey("AiApiKey"))
            {
                dict["AiApiKey"] = string.Empty;
            }
            return dict;
        }

        public string LayGiaoDienMacDinh()
        {
            try
            {
                string mode = _cfgDal.GetGiaTri("GiaoDienCheDo", "Light");
                return string.Equals(mode, "Dark", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";
            }
            catch
            {
                return "Light";
            }
        }

        public List<CauHinhHeThong> LayTatCaCauHinh()
        {
            _auth.RequireChuCuaHang();
            List<CauHinhHeThong> list = _cfgDal.GetAll();
            foreach (CauHinhHeThong item in list)
            {
                if (string.Equals(item.KhoaCauHinh, "AiApiKey", StringComparison.OrdinalIgnoreCase))
                {
                    item.GiaTri = string.Empty;
                }
            }
            return list;
        }

        public void LuuTuyChonGiaoDien(string cheDo, bool batAmThanh)
        {
            _auth.RequireAuthenticated();
            string mode = string.Equals(cheDo, "Dark", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";
            List<CauHinhHeThong> list = new List<CauHinhHeThong>
            {
                new CauHinhHeThong { KhoaCauHinh = "GiaoDienCheDo", GiaTri = mode, MoTa = "Chế độ giao diện (Light hoặc Dark)" },
                new CauHinhHeThong { KhoaCauHinh = "AmThanhBatTat", GiaTri = batAmThanh ? "1" : "0", MoTa = "Bật/tắt âm thanh POS (1=Bật, 0=Tắt)" }
            };
            _cfgDal.SaveCauHinh(list);
        }

        public void LuuCauHinh(string tenCuaHang, string diaChi, string khoGiay, int hanNoNgay)
        {
            _auth.RequireChuCuaHang();
            if (string.IsNullOrWhiteSpace(tenCuaHang))
                throw new ArgumentException("Tên cửa hàng không được để trống.");
            if (khoGiay != "K58" && khoGiay != "K80")
                throw new ArgumentException("Khổ giấy mặc định phải là K58 hoặc K80.");
            if (hanNoNgay <= 0 || hanNoNgay > 3650)
                throw new ArgumentException("Hạn nợ quá hạn phải nằm trong khoảng 1 đến 3650 ngày.");

            List<CauHinhHeThong> list = new List<CauHinhHeThong>
            {
                new CauHinhHeThong { KhoaCauHinh = "TenCuaHang", GiaTri = Clip(tenCuaHang, 250), MoTa = "Tên cửa hàng in trên hóa đơn K58/K80" },
                new CauHinhHeThong { KhoaCauHinh = "DiaChiCuaHang", GiaTri = Clip(diaChi, 250), MoTa = "Địa chỉ cửa hàng in trên hóa đơn" },
                new CauHinhHeThong { KhoaCauHinh = "KhoGiayMacDinh", GiaTri = khoGiay, MoTa = "Khổ giấy in mặc định (K58 hoặc K80)" },
                new CauHinhHeThong { KhoaCauHinh = "HanNoQuaHanNgay", GiaTri = hanNoNgay.ToString(), MoTa = "Số ngày quy định cảnh báo nợ quá hạn" }
            };
            _cfgDal.SaveCauHinh(list);
        }

        public void LuuCauHinh(
            string tenCuaHang, string diaChi, string khoGiay, int hanNoNgay,
            string nganHangMa, string soTaiKhoan, string chuTaiKhoan, string aiApiKey)
        {
            LuuCauHinh(tenCuaHang, diaChi, khoGiay, hanNoNgay, nganHangMa, soTaiKhoan, chuTaiKhoan, aiApiKey, null, false);
        }

        public void LuuCauHinh(
            string tenCuaHang, string diaChi, string khoGiay, int hanNoNgay,
            string nganHangMa, string soTaiKhoan, string chuTaiKhoan,
            string aiApiKeyMoi, string aiModel, bool xoaAiKeyDb = false)
        {
            _auth.RequireChuCuaHang();
            if (string.IsNullOrWhiteSpace(tenCuaHang))
                throw new ArgumentException("Tên cửa hàng không được để trống.");
            if (khoGiay != "K58" && khoGiay != "K80")
                throw new ArgumentException("Khổ giấy mặc định phải là K58 hoặc K80.");
            if (hanNoNgay <= 0 || hanNoNgay > 3650)
                throw new ArgumentException("Hạn nợ quá hạn phải nằm trong khoảng 1 đến 3650 ngày.");

            List<CauHinhHeThong> list = new List<CauHinhHeThong>
            {
                new CauHinhHeThong { KhoaCauHinh = "TenCuaHang", GiaTri = Clip(tenCuaHang, 250), MoTa = "Tên cửa hàng in trên hóa đơn K58/K80" },
                new CauHinhHeThong { KhoaCauHinh = "DiaChiCuaHang", GiaTri = Clip(diaChi, 250), MoTa = "Địa chỉ cửa hàng in trên hóa đơn" },
                new CauHinhHeThong { KhoaCauHinh = "KhoGiayMacDinh", GiaTri = khoGiay, MoTa = "Khổ giấy in mặc định (K58 hoặc K80)" },
                new CauHinhHeThong { KhoaCauHinh = "HanNoQuaHanNgay", GiaTri = hanNoNgay.ToString(), MoTa = "Số ngày quy định cảnh báo nợ quá hạn" },
                new CauHinhHeThong { KhoaCauHinh = "NganHangMa", GiaTri = Clip(nganHangMa, 50).ToUpper(), MoTa = "Mã ngân hàng VietQR (VD: VCB, MB, TCB, BIDV)" },
                new CauHinhHeThong { KhoaCauHinh = "SoTaiKhoan", GiaTri = Clip(soTaiKhoan, 80), MoTa = "Số tài khoản ngân hàng nhận chuyển khoản VietQR" },
                new CauHinhHeThong { KhoaCauHinh = "ChuTaiKhoan", GiaTri = Clip(chuTaiKhoan, 150), MoTa = "Tên chủ tài khoản ngân hàng" }
            };

            if (aiModel != null)
            {
                list.Add(new CauHinhHeThong { KhoaCauHinh = "AiModel", GiaTri = Clip(aiModel, 100), MoTa = "Model Gemini AI tùy chọn" });
            }

            if (xoaAiKeyDb)
            {
                list.Add(new CauHinhHeThong { KhoaCauHinh = "AiApiKey", GiaTri = string.Empty, MoTa = "Khóa Gemini API tùy chọn cho trợ lý chatbox" });
            }
            else if (!string.IsNullOrWhiteSpace(aiApiKeyMoi))
            {
                list.Add(new CauHinhHeThong { KhoaCauHinh = "AiApiKey", GiaTri = Clip(aiApiKeyMoi, 250), MoTa = "Khóa Gemini API tùy chọn cho trợ lý chatbox" });
            }

            _cfgDal.SaveCauHinh(list);
        }

        private static string Clip(string value, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            string s = value.Trim();
            return s.Length > maxLen ? s.Substring(0, maxLen) : s;
        }

        public string LayThuMucBackupMacDinh()
        {
            _auth.RequireChuCuaHang();
            return _backupDal.GetDefaultSqlBackupFolder();
        }

        public void SaoLuuCSDL(string filePath)
        {
            _auth.RequireChuCuaHang();
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Vui lòng chọn đường dẫn lưu tệp sao lưu (.bak).");

            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            _backupDal.BackupDatabase(filePath.Trim());
        }

        public void PhucHoiCSDL(string filePath)
        {
            _auth.RequireChuCuaHang();
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Vui lòng chọn tệp sao lưu (.bak) để phục hồi.");
            if (!File.Exists(filePath.Trim()))
                throw new FileNotFoundException("Không tìm thấy tệp sao lưu: " + filePath);

            _backupDal.RestoreDatabase(filePath.Trim());
        }
    }
}
