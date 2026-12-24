using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.BUS.Services
{
    public class UnitConversionBUS
    {
        private static readonly object _fileLock = new object();
        private readonly AuthGuard _auth;

        public UnitConversionBUS(AuthGuard auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        public static string GetJsonFilePath()
        {
            string[] roots = new string[] { Directory.GetCurrentDirectory(), AppDomain.CurrentDomain.BaseDirectory };
            foreach (string root in roots)
            {
                DirectoryInfo dir = new DirectoryInfo(root);
                for (int i = 0; i < 7 && dir != null; i++)
                {
                    if (File.Exists(Path.Combine(dir.FullName, "QLBanHangTapHoa.sln")))
                    {
                        string assetsDir = Path.Combine(dir.FullName, "assets");
                        if (!Directory.Exists(assetsDir)) Directory.CreateDirectory(assetsDir);
                        return Path.Combine(assetsDir, "unit_conversions.json");
                    }
                    dir = dir.Parent;
                }
            }

            string localAssets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets");
            if (!Directory.Exists(localAssets)) Directory.CreateDirectory(localAssets);
            return Path.Combine(localAssets, "unit_conversions.json");
        }

        private void EnsureSeeded(string path)
        {
            if (File.Exists(path)) return;

            List<UnitConversionDTO> defaults = new List<UnitConversionDTO>
            {
                new UnitConversionDTO { MaHang = "HH001", TenDonViLon = "Thùng", HeSoQuyDoi = 24 },
                new UnitConversionDTO { MaHang = "HH002", TenDonViLon = "Thùng", HeSoQuyDoi = 30 },
                new UnitConversionDTO { MaHang = "HH003", TenDonViLon = "Thùng", HeSoQuyDoi = 48 }
            };
            WriteList(path, defaults);
        }

        public Dictionary<string, UnitConversionDTO> LayTatCa()
        {
            _auth.RequireAuthenticated();
            Dictionary<string, UnitConversionDTO> dict = new Dictionary<string, UnitConversionDTO>(StringComparer.OrdinalIgnoreCase);

            lock (_fileLock)
            {
                string path = GetJsonFilePath();
                EnsureSeeded(path);
                List<UnitConversionDTO> list = ReadList(path);
                foreach (UnitConversionDTO item in list)
                {
                    if (!string.IsNullOrWhiteSpace(item.MaHang) && item.HeSoQuyDoi > 1 && !string.IsNullOrWhiteSpace(item.TenDonViLon))
                    {
                        dict[item.MaHang.Trim()] = item;
                    }
                }
            }
            return dict;
        }

        public UnitConversionDTO LayTheoMaHang(string maHang)
        {
            _auth.RequireAuthenticated();
            if (string.IsNullOrWhiteSpace(maHang)) return null;
            Dictionary<string, UnitConversionDTO> dict = LayTatCa();
            if (dict.TryGetValue(maHang.Trim(), out UnitConversionDTO dto))
            {
                return dto;
            }
            return null;
        }

        public void LuuQuyDoi(string maHang, string tenDonViLon, int heSoQuyDoi)
        {
            _auth.RequireAuthenticated();
            if (string.IsNullOrWhiteSpace(maHang)) return;

            string code = maHang.Trim().ToUpper();
            lock (_fileLock)
            {
                string path = GetJsonFilePath();
                EnsureSeeded(path);
                List<UnitConversionDTO> list = ReadList(path);

                list.RemoveAll(x => string.Equals(x.MaHang, code, StringComparison.OrdinalIgnoreCase));

                if (heSoQuyDoi > 1 && !string.IsNullOrWhiteSpace(tenDonViLon))
                {
                    list.Add(new UnitConversionDTO
                    {
                        MaHang = code,
                        TenDonViLon = tenDonViLon.Trim(),
                        HeSoQuyDoi = heSoQuyDoi
                    });
                }

                WriteList(path, list);
            }
        }

        private static List<UnitConversionDTO> ReadList(string path)
        {
            List<UnitConversionDTO> result = new List<UnitConversionDTO>();
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                MatchCollection objMatches = Regex.Matches(json, @"\{[^{}]*\}");
                foreach (Match m in objMatches)
                {
                    string obj = m.Value;
                    string maHang = ExtractStringField(obj, "MaHang");
                    string tenDvl = ExtractStringField(obj, "TenDonViLon");
                    int heSo = ExtractIntField(obj, "HeSoQuyDoi");
                    if (!string.IsNullOrWhiteSpace(maHang) && !string.IsNullOrWhiteSpace(tenDvl) && heSo > 1)
                    {
                        result.Add(new UnitConversionDTO
                        {
                            MaHang = maHang.Trim(),
                            TenDonViLon = tenDvl.Trim(),
                            HeSoQuyDoi = heSo
                        });
                    }
                }
            }
            catch
            {
            }
            return result;
        }

        private static void WriteList(string path, List<UnitConversionDTO> list)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[");
            for (int i = 0; i < list.Count; i++)
            {
                UnitConversionDTO item = list[i];
                sb.Append("  { \"MaHang\": \"");
                sb.Append(EscapeJson(item.MaHang));
                sb.Append("\", \"TenDonViLon\": \"");
                sb.Append(EscapeJson(item.TenDonViLon));
                sb.Append("\", \"HeSoQuyDoi\": ");
                sb.Append(item.HeSoQuyDoi);
                sb.Append(i < list.Count - 1 ? " }," : " }");
                sb.AppendLine();
            }
            sb.AppendLine("]");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static string ExtractStringField(string obj, string key)
        {
            Match m = Regex.Match(obj, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"");
            if (!m.Success) return string.Empty;
            return m.Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        private static int ExtractIntField(string obj, string key)
        {
            Match m = Regex.Match(obj, "\"" + Regex.Escape(key) + "\"\\s*:\\s*(\\d+)");
            if (!m.Success) return 0;
            return int.TryParse(m.Groups[1].Value, out int val) ? val : 0;
        }

        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
        }
    }
}
