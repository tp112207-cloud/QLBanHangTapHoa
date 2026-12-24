using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.DAL.Repositories;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Shared.DTO.ViewModels;

namespace QLBanHang.Backend.BUS.Services
{
    public class ChatAssistantBUS
    {
        private const string DefaultAiModel = "gemini-4-hydrogen";
        public static readonly string[] SuggestedAiModels = new[]
        {
            "gemini-4-hydrogen",
            "gemini-3.6-flash",
            "gemini-3.5-flash-lite"
        };
        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };

        public string[] LayDanhSachModelGoiY() => SuggestedAiModels;

        private readonly AuthGuard _auth;
        private readonly HangHoaBUS _hangHoaBus;
        private readonly ThongKeBUS _thongKeBus;
        private readonly CongNoBUS _congNoBus;
        private readonly UnitConversionBUS _unitBus;
        private readonly IConfiguration _configuration;
        private readonly CauHinhDAL _cfgDal = new CauHinhDAL();

        public ChatAssistantBUS(
            AuthGuard auth,
            HangHoaBUS hangHoaBus,
            ThongKeBUS thongKeBus,
            CongNoBUS congNoBus,
            UnitConversionBUS unitBus,
            IConfiguration configuration)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
            _hangHoaBus = hangHoaBus ?? throw new ArgumentNullException(nameof(hangHoaBus));
            _thongKeBus = thongKeBus ?? throw new ArgumentNullException(nameof(thongKeBus));
            _congNoBus = congNoBus ?? throw new ArgumentNullException(nameof(congNoBus));
            _unitBus = unitBus ?? throw new ArgumentNullException(nameof(unitBus));
            _configuration = configuration;
        }

        private (string ApiKey, string Model, string Source) ResolveAiConfig()
        {
            string dbKey = _cfgDal.GetGiaTri("AiApiKey", string.Empty);
            string cfgKey = _configuration?["AiSettings:ApiKey"];
            string envKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");

            string apiKey;
            string source;
            if (!string.IsNullOrWhiteSpace(dbKey))
            {
                apiKey = dbKey.Trim();
                source = "Database";
            }
            else if (!string.IsNullOrWhiteSpace(cfgKey))
            {
                apiKey = cfgKey.Trim();
                source = "Server/Environment";
            }
            else if (!string.IsNullOrWhiteSpace(envKey))
            {
                apiKey = envKey.Trim();
                source = "Server/Environment";
            }
            else
            {
                apiKey = string.Empty;
                source = "None";
            }

            string dbModel = _cfgDal.GetGiaTri("AiModel", string.Empty);
            string cfgModel = _configuration?["AiSettings:Model"];
            string rawModel = !string.IsNullOrWhiteSpace(dbModel)
                ? dbModel.Trim()
                : (!string.IsNullOrWhiteSpace(cfgModel) ? cfgModel.Trim() : DefaultAiModel);

            return (apiKey, SanitizeModelName(rawModel), source);
        }

        private static string SanitizeModelName(string model)
        {
            if (string.IsNullOrWhiteSpace(model)) return DefaultAiModel;
            string m = model.Trim();
            if (m.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
            {
                m = m.Substring(7).Trim();
            }
            return Regex.IsMatch(m, @"^[a-zA-Z0-9.\-_]+$") ? m : DefaultAiModel;
        }

        public string LayNguonCauHinhAi()
        {
            _auth.RequireAuthenticated();
            return ResolveAiConfig().Source;
        }

        public string LayModelAiHienTai()
        {
            _auth.RequireAuthenticated();
            return ResolveAiConfig().Model;
        }

        public bool DaKetNoiAi => !string.Equals(LayNguonCauHinhAi(), "None", StringComparison.Ordinal);

        public Task<(bool ThanhCong, string ThongBao)> KiemTraKetNoiAiAsync(string apiKeyTamThoi = null, string modelTamThoi = null)
        {
            return TestAiConnectionAsync(apiKeyTamThoi, modelTamThoi);
        }

        public async Task<(bool ThanhCong, string ThongBao)> TestAiConnectionAsync(string apiKey = null, string model = null)
        {
            _auth.RequireChuCuaHang();

            var resolved = ResolveAiConfig();
            string keyToTest;
            string sourceLabel;
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                keyToTest = apiKey.Trim();
                sourceLabel = "Ô nhập trên form";
            }
            else if (!string.IsNullOrWhiteSpace(resolved.ApiKey))
            {
                keyToTest = resolved.ApiKey;
                sourceLabel = resolved.Source;
            }
            else
            {
                return (false, "Chưa tìm thấy API Key trong ô nhập, CSDL hay cấu hình hệ thống (User Secrets / Biến môi trường).");
            }

            string modelToTest = !string.IsNullOrWhiteSpace(model)
                ? SanitizeModelName(model)
                : resolved.Model;

            try
            {
                var testContents = new[]
                {
                    new { role = "user", parts = new[] { new { text = "Trả lời ngắn gọn: OK" } } }
                };

                var (statusCode, reasonPhrase, rawBody) = await SendGeminiGenerateRequestAsync(
                    keyToTest, modelToTest, null, testContents, 64);

                if (statusCode >= 200 && statusCode < 300)
                {
                    return (true, $"Kết nối AI thành công! Model: {modelToTest} (Nguồn key: {sourceLabel}).");
                }

                string errDetail = ExtractGoogleErrorDetail(rawBody, keyToTest, 220);
                string message = !string.IsNullOrWhiteSpace(errDetail)
                    ? $"Kết nối thất bại (HTTP {statusCode} - {errDetail}) (Model: {modelToTest}, Nguồn key: {sourceLabel})."
                    : $"Kết nối thất bại (HTTP {statusCode}: {reasonPhrase}) (Model: {modelToTest}, Nguồn key: {sourceLabel}).";

                if (keyToTest.StartsWith("AQ.", StringComparison.OrdinalIgnoreCase) || statusCode == 403 || statusCode == 404)
                {
                    string modelListDiag = await TryListGenerateContentModelsAsync(keyToTest);
                    if (!string.IsNullOrWhiteSpace(modelListDiag))
                    {
                        message += "\n" + modelListDiag;
                    }
                }

                return (false, message);
            }
            catch (TaskCanceledException)
            {
                return (false, $"Kết nối AI quá thời gian chờ (timeout 45s). Model: {modelToTest}, Nguồn key: {sourceLabel}.");
            }
            catch (HttpRequestException ex)
            {
                return (false, $"Không thể kết nối máy chủ Gemini ({ex.Message}).");
            }
            catch (Exception ex)
            {
                return (false, $"Lỗi kiểm tra kết nối AI: {ex.Message}");
            }
        }

        private static string ExtractGoogleErrorDetail(string json, string secretToScrub, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(json)) return string.Empty;
            string status = string.Empty;
            string msg = string.Empty;

            try
            {
                using JsonDocument doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("error", out JsonElement errEl) && errEl.ValueKind == JsonValueKind.Object)
                {
                    if (errEl.TryGetProperty("status", out JsonElement statusEl) && statusEl.ValueKind == JsonValueKind.String)
                        status = statusEl.GetString() ?? string.Empty;
                    if (errEl.TryGetProperty("message", out JsonElement msgEl) && msgEl.ValueKind == JsonValueKind.String)
                        msg = msgEl.GetString() ?? string.Empty;
                }
            }
            catch
            {
                msg = json.Trim();
            }

            if (!string.IsNullOrEmpty(secretToScrub))
            {
                msg = msg.Replace(secretToScrub, "***");
            }
            msg = Regex.Replace(msg, @"\s+", " ").Trim();
            if (msg.Length > maxLen)
            {
                msg = msg.Substring(0, maxLen) + "...";
            }

            if (!string.IsNullOrEmpty(status) && !string.IsNullOrEmpty(msg))
                return $"{status}: {msg}";
            return !string.IsNullOrEmpty(status) ? status : msg;
        }

        private static async Task<string> TryListGenerateContentModelsAsync(string apiKey)
        {
            try
            {
                const string listUrl = "https://generativelanguage.googleapis.com/v1beta/models";
                using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, listUrl);
                req.Headers.Add("x-goog-api-key", apiKey);

                using HttpResponseMessage resp = await _httpClient.SendAsync(req);
                string rawBody = await resp.Content.ReadAsStringAsync();

                if (!resp.IsSuccessStatusCode)
                {
                    string detail = ExtractGoogleErrorDetail(rawBody, apiKey, 160);
                    return $"GET /v1beta/models cũng trả HTTP {(int)resp.StatusCode}" +
                           (string.IsNullOrEmpty(detail) ? "." : $": {detail}");
                }

                List<string> supported = new List<string>();
                using JsonDocument doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.TryGetProperty("models", out JsonElement modelsEl) && modelsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement item in modelsEl.EnumerateArray())
                    {
                        bool canGenerate = false;
                        if (item.TryGetProperty("supportedGenerationMethods", out JsonElement methodsEl) && methodsEl.ValueKind == JsonValueKind.Array)
                        {
                            foreach (JsonElement m in methodsEl.EnumerateArray())
                            {
                                if (string.Equals(m.GetString(), "generateContent", StringComparison.OrdinalIgnoreCase))
                                {
                                    canGenerate = true;
                                    break;
                                }
                            }
                        }
                        if (!canGenerate) continue;

                        if (item.TryGetProperty("name", out JsonElement nameEl) && nameEl.ValueKind == JsonValueKind.String)
                        {
                            string name = nameEl.GetString() ?? string.Empty;
                            if (name.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
                                name = name.Substring(7);
                            if (!string.IsNullOrWhiteSpace(name) && !supported.Contains(name))
                                supported.Add(name);
                        }
                    }
                }

                var top5 = supported
                    .OrderByDescending(x => x.StartsWith("gemini-", StringComparison.OrdinalIgnoreCase))
                    .Take(5)
                    .ToList();

                if (top5.Count > 0)
                    return "Các model khả dụng hỗ trợ generateContent cho key này: " + string.Join(", ", top5);

                return "GET /v1beta/models thành công nhưng không thấy model nào hỗ trợ generateContent cho key này.";
            }
            catch (Exception ex)
            {
                return $"Không thể tra danh sách model qua GET /v1beta/models ({ex.Message}).";
            }
        }

        public string[] LayGoiYNhanh()
        {
            _auth.RequireAuthenticated();
            if (_auth.Session.IsChuCuaHang)
            {
                return new string[]
                {
                    "Doanh thu hôm nay",
                    "Hàng sắp hết",
                    "Khách nợ quá hạn",
                    "Top bán chạy",
                    "Tra giá Coca"
                };
            }
            return new string[]
            {
                "Hàng sắp hết",
                "Tra giá Coca",
                "Mì Hảo Hảo còn bao nhiêu",
                "Phím tắt POS"
            };
        }

        public string TraLoi(string cauHoi)
        {
            return TraLoiAsync(cauHoi).GetAwaiter().GetResult();
        }

        public Task<string> TraLoiAsync(string cauHoi)
        {
            return TraLoiAsync(cauHoi, null);
        }

        public async Task<string> TraLoiAsync(string cauHoi, IReadOnlyList<(bool IsUser, string Text)> lichSu)
        {
            _auth.RequireAuthenticated();
            if (string.IsNullOrWhiteSpace(cauHoi))
            {
                return "Bạn hãy nhập câu hỏi hoặc bấm vào các nút gợi ý nhanh bên dưới nhé.";
            }

            string trimmed = cauHoi.Trim();
            var aiConfig = ResolveAiConfig();

            // AI-First: When an API Key is configured, send EVERY question directly to Gemini
            // (with role-filtered SQL context, up to 10 recent turns, and domain-locked system_instruction).
            if (!string.IsNullOrWhiteSpace(aiConfig.ApiKey))
            {
                var (ok, aiReply, errCode) = await TryCallGeminiAiFirstAsync(aiConfig.ApiKey, aiConfig.Model, trimmed, lichSu);
                if (ok && !string.IsNullOrWhiteSpace(aiReply))
                {
                    return aiReply;
                }

                string offlineReply = TraLoiOffline(trimmed);
                string reason = string.IsNullOrWhiteSpace(errCode) ? "Lỗi không xác định" : errCode;
                return $"{offlineReply}\n\n(Chế độ Offline — không gọi được AI: {reason})";
            }

            return TraLoiOffline(trimmed);
        }

        private string TraLoiOffline(string trimmed)
        {
            string norm = NormalizeVi(trimmed);
            string hoTen = string.IsNullOrWhiteSpace(_auth.Session.HoTen) ? "bạn" : _auth.Session.HoTen;

            // 0. Friendly conversational greetings / thanks / identity
            if (IsGreeting(norm))
            {
                return $"Chào {hoTen}! Mình là trợ lý của Tạp Hóa Thanh Trúc. Hôm nay mình có thể giúp gì cho bạn? " +
                       "Bạn có thể hỏi giá hàng, tồn kho, tính nhẩm nhanh (vd: 45k + 12k)" +
                       (_auth.Session.IsChuCuaHang ? ", xem doanh thu, lợi nhuận hoặc công nợ." : " hoặc phím tắt POS.");
            }
            if (ContainsAny(norm, new[] { "cam on", "thank", "tuyet voi", "ok roi", "tot lam" }))
            {
                return $"Không có gì đâu {hoTen}! Cần hỗ trợ tra cứu hay tính tiền nhanh cứ nhắn mình nhé.";
            }
            if (ContainsAny(norm, new[] { "ban la ai", "ten gi", "gioi thieu", "khoe khong" }))
            {
                return "Mình là Trợ lý thông minh tích hợp sẵn trong hệ thống bán hàng Tạp Hóa Thanh Trúc — luôn sẵn sàng hỗ trợ tra giá, kiểm kho, tính nhẩm nhanh và báo cáo bán hàng!";
            }

            // 1. Safe Mental Math Evaluator (e.g. "1+1=?", "45k + 12k", "25000*3")
            string mathReply = TryEvaluateMath(trimmed);
            if (!string.IsNullOrEmpty(mathReply))
            {
                return mathReply;
            }

            // 2. Revenue / Profit / Best-sellers (Owner only - strict AuthGuard)
            if (ContainsAny(norm, new[] { "doanh thu", "loi nhuan", "lai gop", "ban chay", "top ", "bao cao", "ban duoc bao nhieu" }))
            {
                try
                {
                    _auth.RequireChuCuaHang();
                }
                catch (UnauthorizedAccessException)
                {
                    return "Chức năng xem doanh thu/lợi nhuận chỉ dành cho Chủ cửa hàng theo quy định phân quyền.";
                }
                return HandleRevenueOrTop(norm);
            }

            // 3. Debt & Overdue Debt (Owner only - strict AuthGuard)
            if (ContainsAny(norm, new[] { "cong no", "no qua han", "ai dang no", "khach no", "danh sach no", "no cua ", "khach hang no" }))
            {
                try
                {
                    _auth.RequireChuCuaHang();
                }
                catch (UnauthorizedAccessException)
                {
                    return "Chức năng xem công nợ & nợ quá hạn chỉ dành cho Chủ cửa hàng theo quy định phân quyền.";
                }
                return HandleDebtQuery(norm);
            }

            // 4. Low Stock (Owner & Staff)
            if (ContainsAny(norm, new[] { "hang sap het", "ton thap", "sap het", "can nhap", "het hang" }))
            {
                return HandleLowStock();
            }

            // 5. POS Shortcuts & Help (Owner & Staff)
            if (ContainsAny(norm, new[] { "phim tat", "huong dan", "cach ghi no", "cach in", "treo don", "tro giup", "vietqr", "chuyen khoan" }))
            {
                return HandleHelpGuide();
            }

            // 6. Product Price & Stock lookup with anti-spam guard
            string productReply = TryHandleProductLookup(norm);
            if (!string.IsNullOrEmpty(productReply))
            {
                return productReply;
            }

            if (_auth.Session.IsChuCuaHang)
            {
                return "Mình chưa hiểu rõ câu hỏi này. Bạn có thể thử:\n" +
                       "• \"Doanh thu hôm nay\" hoặc \"Lợi nhuận tháng này\"\n" +
                       "• \"Top bán chạy\"\n" +
                       "• \"Hàng sắp hết\"\n" +
                       "• \"Khách nợ quá hạn\" hoặc \"Nợ của Nguyễn Văn An\"\n" +
                       "• \"Giá Coca\" hoặc \"45k + 12k\"";
            }

            return "Mình chưa hiểu rõ câu hỏi này. Với quyền Nhân viên, bạn có thể thử:\n" +
                   "• \"Giá Coca\" hoặc \"Tìm nước mắm\"\n" +
                   "• \"Mì Hảo Hảo còn bao nhiêu\"\n" +
                   "• \"Hàng sắp hết\"\n" +
                   "• \"Phím tắt POS\" hoặc \"45k + 12k\"";
        }

        private static bool IsGreeting(string norm)
        {
            if (norm == "hi" || norm == "hello" || norm == "alo" || norm == "chao" || norm == "xin chao" || norm == "hey")
                return true;
            return norm.StartsWith("xin chao ") || norm.StartsWith("chao ") || norm.StartsWith("hello ");
        }

        private static string TryEvaluateMath(string input)
        {
            string s = input.Trim().ToLowerInvariant();
            s = Regex.Replace(s, @"^(tính|tinh|bằng bao nhiêu|bang bao nhieu|tính giúp|tinh giup)\s+", "");
            s = Regex.Replace(s, @"(\s*=\s*\?|\s*=\s*|\s*\?|\s*đ|\s*vnd|\s*d)+$", "").Trim();

            // Must contain at least one arithmetic operator and digits
            if (!Regex.IsMatch(s, @"\d") || !Regex.IsMatch(s, @"[\+\-\*/x×÷:]"))
                return null;

            // Normalize user-friendly multiplication/division & "k" suffix
            s = s.Replace("×", "*").Replace("÷", "/").Replace(":", "/").Replace(",", ".");
            s = Regex.Replace(s, @"(\d)\s*x\s*(\d)", "$1*$2");
            s = Regex.Replace(s, @"(\d+(?:\.\d+)?)\s*k\b", m =>
            {
                if (double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                    return (v * 1000.0).ToString("0.######", CultureInfo.InvariantCulture);
                return m.Value;
            });

            // Reject anything that isn't a pure arithmetic expression
            if (!Regex.IsMatch(s, @"^[0-9\.\+\-\*/\(\)\s]+$"))
                return null;

            try
            {
                MathParser parser = new MathParser(s);
                double result = parser.Parse();
                if (double.IsNaN(result) || double.IsInfinity(result))
                    return "Không thể chia cho 0 hoặc phép tính vượt giới hạn.";

                string formatted = Math.Abs(result - Math.Round(result)) < 1e-9
                    ? Math.Round(result).ToString("#,##0", CultureInfo.InvariantCulture)
                    : result.ToString("#,##0.##", CultureInfo.InvariantCulture);

                return formatted == "2" && Regex.IsMatch(s.Replace(" ", ""), @"^1\+1$")
                    ? "Kết quả: 1 + 1 = 2"
                    : $"Kết quả tính nhanh: {input.Trim().TrimEnd('?', '=')} = {formatted}";
            }
            catch
            {
                return null;
            }
        }

        private class MathParser
        {
            private readonly string _src;
            private int _pos;

            public MathParser(string src) { _src = src.Replace(" ", ""); }

            public double Parse()
            {
                double v = ParseExpression();
                if (_pos != _src.Length) throw new FormatException("Invalid token");
                return v;
            }

            private double ParseExpression()
            {
                double v = ParseTerm();
                while (_pos < _src.Length)
                {
                    char c = _src[_pos];
                    if (c == '+') { _pos++; v += ParseTerm(); }
                    else if (c == '-') { _pos++; v -= ParseTerm(); }
                    else break;
                }
                return v;
            }

            private double ParseTerm()
            {
                double v = ParseFactor();
                while (_pos < _src.Length)
                {
                    char c = _src[_pos];
                    if (c == '*') { _pos++; v *= ParseFactor(); }
                    else if (c == '/')
                    {
                        _pos++;
                        double denom = ParseFactor();
                        if (Math.Abs(denom) < 1e-12) return double.NaN;
                        v /= denom;
                    }
                    else break;
                }
                return v;
            }

            private double ParseFactor()
            {
                if (_pos >= _src.Length) throw new FormatException("Unexpected end");
                if (_src[_pos] == '+') { _pos++; return ParseFactor(); }
                if (_src[_pos] == '-') { _pos++; return -ParseFactor(); }
                if (_src[_pos] == '(')
                {
                    _pos++;
                    double v = ParseExpression();
                    if (_pos >= _src.Length || _src[_pos] != ')') throw new FormatException("Missing )");
                    _pos++;
                    return v;
                }

                int start = _pos;
                while (_pos < _src.Length && (char.IsDigit(_src[_pos]) || _src[_pos] == '.'))
                    _pos++;
                if (start == _pos) throw new FormatException("Expected number");
                return double.Parse(_src.Substring(start, _pos - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }

        private string HandleRevenueOrTop(string norm)
        {
            DateTime today = DateTime.Today;
            if (norm.Contains("ban chay") || norm.Contains("top"))
            {
                List<TopBanChayDTO> top = _thongKeBus.LayTopHangBanChay(today.AddDays(-30), today, 5);
                if (top.Count == 0)
                {
                    return "30 ngày gần đây chưa có hóa đơn hiệu lực để xếp hạng sản phẩm bán chạy.";
                }
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Top sản phẩm bán chạy (30 ngày qua):");
                for (int i = 0; i < top.Count; i++)
                {
                    TopBanChayDTO t = top[i];
                    sb.AppendLine($"{i + 1}. {t.TenHang} — Bán: {t.TongSoLuongBan:#,##0} {t.TenDVT} | DT: {FormatTien(t.TongDoanhThu)} | Lãi: {FormatTien(t.TongLoiNhuan)}");
                }
                return sb.ToString().TrimEnd();
            }

            if (norm.Contains("thang"))
            {
                DateTime start = new DateTime(today.Year, today.Month, 1);
                List<ThongKeDoanhThuDTO> rows = _thongKeBus.ThongKeDoanhThuLoiNhuan(start, today, "Ngay");
                decimal dt = 0m, von = 0m, ck = 0m, ln = 0m;
                int soHd = 0;
                foreach (ThongKeDoanhThuDTO r in rows)
                {
                    soHd += r.SoHoaDon;
                    dt += r.DoanhThu;
                    von += r.TienVon;
                    ck += r.ChietKhau;
                    ln += r.LoiNhuanGop;
                }
                return $"Báo cáo tháng {today:MM/yyyy} (đến {today:dd/MM/yyyy}):\n" +
                       $"• Số hóa đơn: {soHd:#,##0}\n" +
                       $"• Doanh thu: {FormatTien(dt)}\n" +
                       $"• Tiền vốn: {FormatTien(von)}\n" +
                       $"• Chiết khấu: {FormatTien(ck)}\n" +
                       $"• Lợi nhuận gộp: {FormatTien(ln)}";
            }

            DashboardKpiDTO kpi = _thongKeBus.LayDashboard();
            List<ThongKeDoanhThuDTO> todayRows = _thongKeBus.ThongKeDoanhThuLoiNhuan(today, today, "Ngay");
            decimal tVon = 0m, tCk = 0m, tLn = 0m;
            foreach (ThongKeDoanhThuDTO r in todayRows)
            {
                tVon += r.TienVon;
                tCk += r.ChietKhau;
                tLn += r.LoiNhuanGop;
            }
            return $"Báo cáo hôm nay ({today:dd/MM/yyyy}):\n" +
                   $"• Số hóa đơn: {kpi.SoHoaDonHomNay:#,##0}\n" +
                   $"• Doanh thu: {FormatTien(kpi.DoanhThuHomNay)}\n" +
                   $"• Tiền vốn: {FormatTien(tVon)}\n" +
                   $"• Chiết khấu: {FormatTien(tCk)}\n" +
                   $"• Lợi nhuận gộp: {FormatTien(tLn)}";
        }

        private string HandleDebtQuery(string norm)
        {
            if (norm.Contains("no cua "))
            {
                int idx = norm.IndexOf("no cua ", StringComparison.Ordinal);
                string kw = norm.Substring(idx + 7).Trim();
                List<CongNoDoiTuongDTO> matched = _congNoBus.LayCongNoKhachHang(false, kw);
                if (matched.Count == 0)
                    return $"Không tìm thấy khách hàng nào khớp với \"{kw}\".";

                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"Thông tin công nợ khớp với \"{kw}\":");
                int max = Math.Min(5, matched.Count);
                for (int i = 0; i < max; i++)
                {
                    CongNoDoiTuongDTO c = matched[i];
                    string status = c.QuaHan ? $" — QUÁ HẠN {c.SoNgayNo} ngày" : string.Empty;
                    sb.AppendLine($"• {c.TenDoiTuong} ({(string.IsNullOrEmpty(c.SoDienThoai) ? "không SĐT" : c.SoDienThoai)}): {FormatTien(c.CongNo)}{status}");
                }
                return sb.ToString().TrimEnd();
            }

            if (norm.Contains("qua han"))
            {
                List<CongNoDoiTuongDTO> overdue = _thongKeBus.LayDashboard().KhachNoQuaHan;
                if (overdue == null || overdue.Count == 0)
                    return "Hiện không có khách hàng nào nợ quá hạn. Công nợ đều trong thời hạn cho phép.";

                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"Có {overdue.Count} khách hàng nợ quá hạn:");
                foreach (CongNoDoiTuongDTO c in overdue)
                {
                    sb.AppendLine($"• {c.TenDoiTuong} ({c.SoDienThoai}): {FormatTien(c.CongNo)} ({c.SoNgayNo} ngày)");
                }
                return sb.ToString().TrimEnd();
            }

            List<CongNoDoiTuongDTO> debtors = _congNoBus.LayCongNoKhachHang(true, string.Empty);
            if (debtors.Count == 0)
                return "Hiện không có khách hàng nào đang nợ cửa hàng.";

            decimal totalDebt = 0m;
            foreach (CongNoDoiTuongDTO d in debtors) totalDebt += d.CongNo;
            StringBuilder sbAll = new StringBuilder();
            sbAll.AppendLine($"Hiện có {debtors.Count} khách hàng đang nợ (Tổng: {FormatTien(totalDebt)}):");
            int take = Math.Min(6, debtors.Count);
            for (int i = 0; i < take; i++)
            {
                CongNoDoiTuongDTO d = debtors[i];
                sbAll.AppendLine($"• {d.TenDoiTuong}: {FormatTien(d.CongNo)}{(d.QuaHan ? " [Quá hạn]" : string.Empty)}");
            }
            return sbAll.ToString().TrimEnd();
        }

        private string HandleLowStock()
        {
            List<HangHoa> low = _hangHoaBus.LayHangTonThap();
            if (low.Count == 0)
            {
                List<HangHoa> all = _hangHoaBus.LayDanhSach(true, string.Empty, null);
                all.Sort((a, b) => a.SoLuongTon.CompareTo(b.SoLuongTon));
                StringBuilder sbOk = new StringBuilder();
                sbOk.AppendLine("Kho hàng hiện ổn định — chưa có mặt hàng nào dưới mức tồn tối thiểu.");
                if (all.Count > 0)
                {
                    sbOk.AppendLine("3 mặt hàng có tồn thấp nhất hiện tại:");
                    int n = Math.Min(3, all.Count);
                    for (int i = 0; i < n; i++)
                    {
                        sbOk.AppendLine($"• {all[i].TenHang}: còn {all[i].SoLuongTon:#,##0} {all[i].TenDVT} (tối thiểu {all[i].TonToiThieu:#,##0})");
                    }
                }
                return sbOk.ToString().TrimEnd();
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Cảnh báo có {low.Count} mặt hàng sắp hết (Tồn <= Tối thiểu):");
            int limit = Math.Min(10, low.Count);
            for (int i = 0; i < limit; i++)
            {
                HangHoa h = low[i];
                sb.AppendLine($"• [{h.MaHang}] {h.TenHang}: còn {h.SoLuongTon:#,##0} {h.TenDVT} (tối thiểu {h.TonToiThieu:#,##0})");
            }
            return sb.ToString().TrimEnd();
        }

        private static string HandleHelpGuide()
        {
            return "Hướng dẫn thao tác & phím tắt POS:\n" +
                   "• F2: Đưa con trỏ vào ô quét mã vạch / tìm hàng\n" +
                   "• F9: Thanh toán nhanh (lưu hóa đơn)\n" +
                   "• F10: Thanh toán & In hóa đơn nhiệt K58/K80\n" +
                   "• ESC: Tạo đơn mới ở tab hiện tại\n" +
                   "• Treo đơn: Thanh tab Đơn 1 | Đơn 2 | + (tối đa 6 đơn song song)\n" +
                   "• Đổi Lẻ/Thùng: Bấm vào nút đơn vị có biểu tượng ⇄ trên giỏ hàng\n" +
                   "• Ghi nợ: Bắt buộc chọn Khách hàng (khóa F9/F10 nếu là Khách lẻ)\n" +
                   "• Chuyển khoản: Mở mã VietQR tự động theo cấu hình ngân hàng";
        }

        private string TryHandleProductLookup(string norm)
        {
            bool explicitLookup = ContainsAny(norm, new[] { "gia ", " gia", "ton kho", "con bao nhieu", "tim ", "tra ", "kiem tra", "ban bao nhieu", "con khong", "ma vach", "thung " });
            string cleaned = RemoveStopWords(norm);

            // Anti-spam guard: reject empty or 1-char vague queries
            if (string.IsNullOrWhiteSpace(cleaned) || cleaned.Length < 2)
                return null;
            if (!explicitLookup && cleaned.Length < 3)
                return null;

            List<HangHoa> all = _hangHoaBus.LayDanhSach(true, string.Empty, null);
            Dictionary<string, UnitConversionDTO> convs = _unitBus.LayTatCa();
            List<HangHoa> matches = new List<HangHoa>();
            string[] tokens = cleaned.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (HangHoa hh in all)
            {
                string hay = NormalizeVi(hh.MaHang + " " + (hh.MaVach ?? string.Empty) + " " + hh.TenHang);
                if (hay.Contains(cleaned))
                {
                    matches.Add(hh);
                }
                else if (tokens.Length > 0 && tokens.Length <= 4)
                {
                    bool allMatch = true;
                    foreach (string tk in tokens)
                    {
                        if (tk.Length < 2 || !hay.Contains(tk))
                        {
                            allMatch = false;
                            break;
                        }
                    }
                    if (allMatch) matches.Add(hh);
                }
            }

            if (matches.Count == 0)
            {
                if (explicitLookup)
                    return $"Không tìm thấy sản phẩm nào khớp với \"{cleaned}\".";
                return null;
            }

            // Anti-spam guard: if vague query matches too many items without explicit keyword, do not dump catalog
            if (!explicitLookup && matches.Count > 5)
                return null;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Tìm thấy {matches.Count} sản phẩm phù hợp:");
            int limit = Math.Min(5, matches.Count);
            for (int i = 0; i < limit; i++)
            {
                HangHoa h = matches[i];
                string warn = h.SoLuongTon <= h.TonToiThieu ? " [Tồn thấp]" : string.Empty;
                sb.Append($"• [{h.MaHang}] {h.TenHang}\n  Giá bán: {FormatTien(h.GiaBan)} / {h.TenDVT} | Tồn: {h.SoLuongTon:#,##0} {h.TenDVT}{warn}");

                if (convs.TryGetValue(h.MaHang, out UnitConversionDTO conv) && conv.HeSoQuyDoi > 1)
                {
                    sb.Append($"\n  Quy đổi: 1 {conv.TenDonViLon} = {conv.HeSoQuyDoi} {h.TenDVT} ({FormatTien(h.GiaBan * conv.HeSoQuyDoi)}/{conv.TenDonViLon})");
                }
                sb.AppendLine();
            }
            return sb.ToString().TrimEnd();
        }

        private string BuildSystemInstruction()
        {
            bool isOwner = _auth.Session.IsChuCuaHang;
            string roleRule = isOwner
                ? "Vai trò ChuCuaHang: được trả lời đầy đủ doanh thu, giá vốn, lợi nhuận, top bán chạy và công nợ."
                : "QUYỀN NhanVien (NGHIÊM NGẶT): TUYỆT ĐỐI KHÔNG tiết lộ/ước lượng doanh thu, lợi nhuận, giá nhập/giá vốn, báo cáo tài chính hoặc công nợ KH/NCC; từ chối lịch sự và nêu rõ chỉ Chủ cửa hàng mới xem được.";

            return $"Bạn là Trợ lý AI nội bộ của Tạp Hóa Thanh Trúc (Người hỏi: {_auth.Session.HoTen}, {_auth.Session.VaiTro}). " +
                   "Trả lời tiếng Việt tự nhiên, ngắn gọn, chính xác theo [SQL] được cấp (không bịa số liệu); định dạng tiền dạng #,##0 ₫. " +
                   "Phạm vi: bán hàng tạp hóa, giá/tồn kho, quy đổi Lẻ/Thùng, tính nhẩm tiền hàng/tiền thối, báo cáo và thao tác POS; từ chối lịch sự câu hỏi ngoài chuyên ngành. " +
                   roleRule;
        }

        private string BuildLiveStoreContext()
        {
            bool isOwner = _auth.Session.IsChuCuaHang;
            DateTime today = DateTime.Today;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"[SQL {today:dd/MM/yyyy}|Role:{_auth.Session.VaiTro}|ĐVT tiền:VNĐ]");

            // Shared catalog (strictly NO GiaNhap for NhanVien)
            try
            {
                List<HangHoa> allProducts = _hangHoaBus.LayDanhSach(true, string.Empty, null);
                Dictionary<string, UnitConversionDTO> convs = _unitBus.LayTatCa();
                sb.AppendLine(isOwner
                    ? $"HH({allProducts.Count}) Ma|Ten|DVT|GiaBan|GiaNhap|Ton/Min|QuyDoi:"
                    : $"HH({allProducts.Count}) Ma|Ten|DVT|GiaBan|Ton/Min|QuyDoi:");

                int maxProducts = Math.Min(60, allProducts.Count);
                for (int i = 0; i < maxProducts; i++)
                {
                    HangHoa h = allProducts[i];
                    string low = h.SoLuongTon <= h.TonToiThieu ? "[TồnThấp]" : string.Empty;
                    string cost = isOwner ? $"|{h.GiaNhap:0}" : string.Empty;
                    string convStr = string.Empty;
                    if (convs.TryGetValue(h.MaHang, out UnitConversionDTO conv) && conv.HeSoQuyDoi > 1)
                    {
                        convStr = $"|1{conv.TenDonViLon}={conv.HeSoQuyDoi}({h.GiaBan * conv.HeSoQuyDoi:0})";
                    }
                    sb.AppendLine($"{h.MaHang}|{h.TenHang}|{h.TenDVT}|{h.GiaBan:0}{cost}|{h.SoLuongTon}/{h.TonToiThieu}{low}{convStr}");
                }
            }
            catch { }

            sb.AppendLine("POS: F2(Quét/Tìm), F9(Thanh toán), F10(TT&In K58/K80), ESC(Đơn mới), Treo<=6 đơn, Đổi Lẻ↔Thùng, VietQR, Ghi nợ bắt buộc chọn KH.");

            // Owner-only financial & debt snapshot
            if (isOwner)
            {
                try
                {
                    DashboardKpiDTO kpi = _thongKeBus.LayDashboard();
                    List<ThongKeDoanhThuDTO> todayRows = _thongKeBus.ThongKeDoanhThuLoiNhuan(today, today, "Ngay");
                    sb.AppendLine($"HômNay: HD={kpi.SoHoaDonHomNay}|DT={kpi.DoanhThuHomNay:0}|Von={todayRows.Sum(r => r.TienVon):0}|CK={todayRows.Sum(r => r.ChietKhau):0}|LaiGop={todayRows.Sum(r => r.LoiNhuanGop):0}|TonThap={kpi.SoHangTonThap}|NoQuaHan={kpi.SoKhachNoQuaHan}");

                    DateTime monthStart = new DateTime(today.Year, today.Month, 1);
                    List<ThongKeDoanhThuDTO> monthRows = _thongKeBus.ThongKeDoanhThuLoiNhuan(monthStart, today, "Ngay");
                    sb.AppendLine($"Tháng {today:MM/yyyy}: HD={monthRows.Sum(r => r.SoHoaDon)}|DT={monthRows.Sum(r => r.DoanhThu):0}|Von={monthRows.Sum(r => r.TienVon):0}|CK={monthRows.Sum(r => r.ChietKhau):0}|LaiGop={monthRows.Sum(r => r.LoiNhuanGop):0}");

                    List<TopBanChayDTO> top = _thongKeBus.LayTopHangBanChay(today.AddDays(-30), today, 5);
                    if (top.Count > 0)
                    {
                        sb.AppendLine("Top30ng: " + string.Join("; ", top.Select((t, idx) => $"{idx + 1}.{t.TenHang}({t.TongSoLuongBan}{t.TenDVT},DT:{t.TongDoanhThu:0},Lãi:{t.TongLoiNhuan:0})")));
                    }

                    List<CongNoDoiTuongDTO> khNo = _congNoBus.LayCongNoKhachHang(true, string.Empty);
                    sb.AppendLine($"NoKH({khNo.Count},Tổng:{khNo.Sum(x => x.CongNo):0}): " +
                                  (khNo.Count == 0 ? "0" : string.Join("; ", khNo.Take(10).Select(c => $"{c.TenDoiTuong}:{c.CongNo:0}({c.SoNgayNo}ng{(c.QuaHan ? ",QH" : "")})"))));

                    List<CongNoDoiTuongDTO> nccNo = _congNoBus.LayCongNoNhaCungCap(true, string.Empty);
                    sb.AppendLine($"NoNCC({nccNo.Count},Tổng:{nccNo.Sum(x => x.CongNo):0}): " +
                                  (nccNo.Count == 0 ? "0" : string.Join("; ", nccNo.Take(10).Select(n => $"{n.TenDoiTuong}:{n.CongNo:0}({n.SoNgayNo}ng{(n.QuaHan ? ",QH" : "")})"))));
                }
                catch { }
            }

            return sb.ToString().Trim();
        }

        private static string StripOfflineFallbackNote(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            int idx = text.IndexOf("\n\n(Chế độ Offline", StringComparison.OrdinalIgnoreCase);
            return (idx >= 0 ? text.Substring(0, idx) : text).Trim();
        }

        private static async Task<(int StatusCode, string ReasonPhrase, string RawBody)> SendGeminiGenerateRequestAsync(
            string apiKey, string modelName, string systemInstructionText, object contentsPayload, int maxOutputTokens = 512)
        {
            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{modelName}:generateContent";

            for (int attempt = 0; attempt < 2; attempt++)
            {
                bool includeThinking = attempt == 0;
                object genConfig = includeThinking
                    ? new { maxOutputTokens = maxOutputTokens, thinkingConfig = new { thinkingLevel = "LOW" } }
                    : new { maxOutputTokens = maxOutputTokens };

                object payload = !string.IsNullOrWhiteSpace(systemInstructionText)
                    ? new
                    {
                        system_instruction = new { parts = new[] { new { text = systemInstructionText } } },
                        contents = contentsPayload,
                        generationConfig = genConfig
                    }
                    : new
                    {
                        contents = contentsPayload,
                        generationConfig = genConfig
                    };

                string body = JsonSerializer.Serialize(payload);
                using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, url);
                req.Headers.Add("x-goog-api-key", apiKey);
                req.Content = new StringContent(body, Encoding.UTF8, "application/json");

                using HttpResponseMessage resp = await _httpClient.SendAsync(req);
                int code = (int)resp.StatusCode;
                string rawBody = await resp.Content.ReadAsStringAsync();

                // Compatibility fallback: if model rejects thinkingConfig with HTTP 400, retry once without thinkingConfig
                if (includeThinking && code == 400 && rawBody.IndexOf("thinking", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                return (code, resp.ReasonPhrase, rawBody);
            }

            return (0, "Unknown", string.Empty);
        }

        private static string ExtractCandidateReplyText(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            using JsonDocument doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("candidates", out JsonElement cands) ||
                cands.ValueKind != JsonValueKind.Array || cands.GetArrayLength() == 0)
            {
                return null;
            }

            JsonElement first = cands[0];
            if (!first.TryGetProperty("content", out JsonElement content) ||
                !content.TryGetProperty("parts", out JsonElement parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            StringBuilder sb = new StringBuilder();
            foreach (JsonElement part in parts.EnumerateArray())
            {
                // Skip internal reasoning parts returned by thinking models
                if (part.TryGetProperty("thought", out JsonElement thoughtEl) &&
                    thoughtEl.ValueKind == JsonValueKind.True)
                {
                    continue;
                }

                if (part.TryGetProperty("text", out JsonElement textEl) &&
                    textEl.ValueKind == JsonValueKind.String)
                {
                    string chunk = textEl.GetString();
                    if (!string.IsNullOrEmpty(chunk)) sb.Append(chunk);
                }
            }

            string result = sb.ToString().Trim();
            return string.IsNullOrWhiteSpace(result) ? null : result;
        }

        private async Task<(bool Ok, string Reply, string ErrorCode)> TryCallGeminiAiFirstAsync(
            string apiKey, string model, string userQuestion, IReadOnlyList<(bool IsUser, string Text)> lichSu)
        {
            string systemInstructionText = BuildSystemInstruction();
            string sqlContext = BuildLiveStoreContext();

            // Build normalized conversation history (up to 10 recent turns), always alternating user -> model
            List<(string Role, string Text)> normalizedTurns = new List<(string Role, string Text)>();
            if (lichSu != null && lichSu.Count > 0)
            {
                var recent = lichSu
                    .Select(x => (x.IsUser, Text: StripOfflineFallbackNote(x.Text)))
                    .Where(x => !string.IsNullOrWhiteSpace(x.Text))
                    .TakeLast(10)
                    .ToList();

                int firstUserIdx = recent.FindIndex(x => x.IsUser);
                if (firstUserIdx >= 0)
                {
                    for (int i = firstUserIdx; i < recent.Count; i++)
                    {
                        string role = recent[i].IsUser ? "user" : "model";
                        string text = recent[i].Text;
                        if (normalizedTurns.Count > 0 && normalizedTurns[normalizedTurns.Count - 1].Role == role)
                        {
                            var last = normalizedTurns[normalizedTurns.Count - 1];
                            normalizedTurns[normalizedTurns.Count - 1] = (role, last.Text + "\n" + text);
                        }
                        else
                        {
                            normalizedTurns.Add((role, text));
                        }
                    }
                }
            }

            string currentUserPayload = $"{sqlContext}\n\nCâu hỏi: {userQuestion}";
            if (normalizedTurns.Count > 0 && normalizedTurns[normalizedTurns.Count - 1].Role == "user")
            {
                var last = normalizedTurns[normalizedTurns.Count - 1];
                normalizedTurns[normalizedTurns.Count - 1] = ("user", last.Text + "\n\n" + currentUserPayload);
            }
            else
            {
                normalizedTurns.Add(("user", currentUserPayload));
            }

            var contentsPayload = normalizedTurns.Select(t => new
            {
                role = t.Role,
                parts = new[] { new { text = t.Text } }
            }).ToArray();

            List<string> candidates = new List<string> { SanitizeModelName(model) };
            foreach (string fallback in SuggestedAiModels)
            {
                if (!candidates.Contains(fallback, StringComparer.OrdinalIgnoreCase))
                {
                    candidates.Add(fallback);
                }
            }

            string lastErrorCode = "Lỗi không xác định";
            foreach (string candidateModel in candidates)
            {
                try
                {
                    var (code, _, rawBody) = await SendGeminiGenerateRequestAsync(
                        apiKey, candidateModel, systemInstructionText, contentsPayload, 512);

                    if (code >= 200 && code < 300)
                    {
                        string txt = ExtractCandidateReplyText(rawBody);
                        if (!string.IsNullOrWhiteSpace(txt))
                            return (true, txt, string.Empty);

                        lastErrorCode = "Phản hồi AI rỗng";
                        return (false, null, lastErrorCode);
                    }

                    string statusText = ExtractGoogleErrorStatus(rawBody);
                    lastErrorCode = string.IsNullOrEmpty(statusText) ? $"HTTP {code}" : $"HTTP {code} {statusText}";

                    if (code != 403 && code != 404)
                    {
                        return (false, null, lastErrorCode);
                    }
                }
                catch (TaskCanceledException)
                {
                    return (false, null, "Timeout 45s");
                }
                catch (HttpRequestException)
                {
                    return (false, null, "Lỗi kết nối mạng");
                }
                catch (Exception ex)
                {
                    return (false, null, ex.GetType().Name);
                }
            }
            return (false, null, lastErrorCode);
        }

        private static string ExtractGoogleErrorStatus(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return string.Empty;
            try
            {
                using JsonDocument doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("error", out JsonElement errEl) &&
                    errEl.TryGetProperty("status", out JsonElement statusEl) &&
                    statusEl.ValueKind == JsonValueKind.String)
                {
                    return statusEl.GetString() ?? string.Empty;
                }
            }
            catch { }
            return string.Empty;
        }

        private static string RemoveStopWords(string norm)
        {
            string[] stops = new[]
            {
                "cho hoi", "cho toi", "cho em", "cho anh", "cho chi", "bao nhieu tien", "con bao nhieu",
                "gia ban", "ton kho", "tim kiem", "kiem tra", "san pham", "mat hang", "khong", "giup",
                "cua", "gia", "tim", "tra", "ton", "con", "may", "tien", "ban", "bao", "nhieu", "hang", "la", "nhe", "a", "oi", "dau", "nao"
            };
            string s = " " + norm + " ";
            foreach (string w in stops)
            {
                s = s.Replace(" " + w + " ", " ");
            }
            return Regex.Replace(s, @"\s+", " ").Trim();
        }

        private static bool ContainsAny(string text, string[] keywords)
        {
            foreach (string kw in keywords)
            {
                if (text.Contains(kw)) return true;
            }
            return false;
        }

        private static string NormalizeVi(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            string formD = input.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < formD.Length; i++)
            {
                char ch = formD[i];
                UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat != UnicodeCategory.NonSpacingMark)
                {
                    if (ch == 'đ' || ch == 'Đ') sb.Append('d');
                    else sb.Append(char.ToLowerInvariant(ch));
                }
            }
            string plain = sb.ToString().Normalize(NormalizationForm.FormC);
            plain = Regex.Replace(plain, @"[^a-z0-9\s]", " ");
            plain = Regex.Replace(plain, @"\s+", " ").Trim();
            return plain;
        }

        private static string FormatTien(decimal amount)
        {
            return amount.ToString("#,##0", CultureInfo.InvariantCulture) + " ₫";
        }

        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n");
        }
    }
}
