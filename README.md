<div align="center">

# TẠP HÓA THANH TRÚC — Modern POS & Inventory System

**Hệ thống Quản lý Bán hàng, Kho vận, Công nợ & Trợ lý AI tích hợp**  
*Đồ án Cơ sở 2 — Khoa Công nghệ Thông tin, Trường Đại học Nam Cần Thơ*

<p>
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 8.0" />
  <img src="https://img.shields.io/badge/Blazor-Interactive_Server-5C2D91?style=for-the-badge&logo=blazor&logoColor=white" alt="Blazor Interactive Server" />
  <img src="https://img.shields.io/badge/SQL_Server-13_Tables_3NF-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white" alt="SQL Server 13 Tables 3NF" />
  <img src="https://img.shields.io/badge/Architecture-3--Layer_%2B_ADO.NET-0F766E?style=for-the-badge" alt="3-Layer + ADO.NET" />
  <img src="https://img.shields.io/badge/Gemini_AI-Hybrid_%2B_Offline-10B981?style=for-the-badge&logo=googlegemini&logoColor=white" alt="Gemini AI + Offline" />
</p>

<p>
  <a href="#thong-tin-du-an">Thông tin</a> •
  <a href="#tinh-nang-noi-bat">Tính năng</a> •
  <a href="#kien-truc-he-thong">Kiến trúc</a> •
  <a href="#thu-vien-giao-dien">Giao diện</a> •
  <a href="#co-so-du-lieu">CSDL (3NF)</a> •
  <a href="#bao-mat-phan-quyen">Bảo mật &amp; RBAC</a> •
  <a href="#cai-dat-su-dung">Cài đặt &amp; POS</a>
</p>

<br />

<img src="docs/screenshots/Blazor_POS.png" alt="Màn hình Bán hàng POS Tạp Hóa Thanh Trúc" width="92%" />

</div>

---

<a id="thong-tin-du-an"></a>
## 1. Thông tin dự án

| Hạng mục | Chi tiết |
|---|---|
| **Sinh viên thực hiện** | Trần Thanh Trúc — **MSSV:** `234904` — **Lớp:** `DH23TIN05` |
| **Học phần** | Đồ án Cơ sở 2 — Ngành Công nghệ Thông tin, Trường Đại học Nam Cần Thơ |
| **Công nghệ cốt lõi** | ASP.NET Core Blazor (.NET 8, Interactive Server), C#, ADO.NET (`Microsoft.Data.SqlClient`), SQL Server, Chart.js, Web Audio API, Google Gemini API (`gemini-4-hydrogen`) |
| **Kho mã nguồn** | [https://github.com/tp112207-cloud/QLBanHangTapHoa.git](https://github.com/tp112207-cloud/QLBanHangTapHoa.git) |

---

<a id="tinh-nang-noi-bat"></a>
## 2. Tính năng nổi bật

### Nghiệp vụ cốt lõi (Bám sát 100% SRS)
- **Bán hàng POS tốc độ cao:** Quét mã vạch / tìm nhanh tự gợi ý, chiết khấu theo `%` hoặc `VNĐ`, kiểm tra không bán vượt tồn kho, lưu hóa đơn & trừ tồn nguyên tử trong `SqlTransaction`, in hóa đơn nhiệt **K58 / K80** trực tiếp bằng CSS `@media print`.
- **Quản lý Danh mục (CRUD):** Hàng hóa (hỗ trợ tải ảnh sản phẩm cục bộ), Loại hàng, Đơn vị tính, Khách hàng, Nhà cung cấp; kiểm tra trùng `MaHang`, `MaVach`, `SoDienThoai`; **xóa mềm (`TrangThai = 0`)** bảo toàn lịch sử chứng từ.
- **Nhập hàng kho & Lịch sử nhập:** Chọn nhà cung cấp, thêm nhanh mặt hàng mới ngay trên phiếu nhập, tùy chọn cập nhật giá nhập mới vào danh mục, hỗ trợ thanh toán đủ / một phần (tự động cộng dư nợ NCC), hủy phiếu hoàn tồn an toàn.
- **Công nợ & Sổ quỹ Thu/Chi:** Theo dõi tổng nợ và chi tiết từng hóa đơn/phiếu nhập chưa tất toán, tự động gắn cảnh báo **Quá hạn** theo `HanNoQuaHanNgay`, thu nợ khách hàng / trả nợ nhà cung cấp (`0 < SoTien ≤ CongNo`), ghi nhận phiếu Thu/Chi khác và tra cứu lịch sử.
- **Thống kê, Báo cáo & Sao lưu CSDL:** Tính Doanh thu & Lợi nhuận gộp theo **giá vốn lịch sử chốt lúc bán (`ChiTietHoaDon.GiaVon`)**, xếp hạng Top bán chạy, danh sách hàng tồn thấp (`SoLuongTon ≤ TonToiThieu`), biểu đồ cột/đường **Chart.js** (có Canvas 2D fallback khi offline), xuất báo cáo **`.csv` UTF-8 BOM** mở chuẩn tiếng Việt trên Excel, và Sao lưu / Phục hồi **`.bak`** trực tiếp.

### Tính năng mở rộng vận hành thực tế
- **Treo đơn song song:** Mở tối đa **6 tab đơn hàng độc lập** (`Đơn 1` … `Đơn 6`) phục vụ nhiều khách mua cùng lúc; mỗi tab lưu riêng giỏ hàng, khách hàng, chiết khấu, phương thức thanh toán và ghi chú.
- **Quy đổi nhanh Lẻ ↔ Thùng:** Đổi trực tiếp đơn vị bán ngay trên dòng giỏ hàng (cấu hình tại `assets/unit_conversions.json` — VD: Coca-Cola `1 Thùng = 24 Lon`, Mì Hảo Hảo `1 Thùng = 30 Gói`, Sữa tươi `1 Thùng = 48 Hộp`), tự động quy về đơn vị gốc khi kiểm tồn và lưu `ChiTietHoaDon`.
- **3 chế độ thanh toán thông minh:**
  - `Tiền mặt`: Dãy nút mệnh giá nhanh (`Đủ tiền`, `20K`, `50K`, `100K`, `200K`, `500K`) + tự tính tiền thối lại.
  - `Chuyển khoản`: Tự sinh mã **VietQR động** theo đúng số tiền và nội dung đơn hàng (tự fallback khung thông tin tài khoản sạch đẹp khi offline hoặc chưa cấu hình STK).
  - `Ghi nợ`: Mặc định `Khách đưa = 0` (cho phép trả trước một phần), tự động **khóa nút `F9` / `F10`** và cảnh báo đỏ nếu đang chọn `(Khách lẻ)`.
- **Trợ lý Tạp Hóa AI Hybrid (`gemini-4-hydrogen` + Offline):** Khi đã cấu hình API Key, hệ thống gửi thẳng câu hỏi tới Gemini (`thinkingLevel: LOW`, `maxOutputTokens: 512`, `timeout 45s`) kèm `system_instruction` khóa chuyên ngành, nhớ tối đa **10 lượt hội thoại gần nhất** và ngữ cảnh SQL thực tế lọc chặt theo vai trò; khi mất mạng hoặc lỗi API sẽ tự chuyển mượt sang bộ xử lý Offline (tính nhẩm an toàn, tra giá/tồn kho, phím tắt, báo cáo).
- **Trải nghiệm UI/UX hiện đại:** Hỗ trợ **Clean Light / Obsidian Dark Mode** đồng bộ `localStorage` + CSDL (không chớp màn hình khi tải lại), font `Be Vietnam Pro` + `tabular-nums`, Spotlight Card, Number Ticker và âm thanh máy quét **Web Audio API** (không cần file `.mp3` ngoài).

---

<a id="kien-truc-he-thong"></a>
## 3. Kiến trúc hệ thống

Dự án tuân thủ nghiêm ngặt kiến trúc **3-Layer** trên **.NET 8**: tầng `QLBanHang.Web` tuyệt đối **không** tham chiếu `QLBanHang.Backend.DAL` và **không** chứa câu lệnh SQL hay `SqlConnection`.

```mermaid
flowchart LR
    Web["QLBanHang.Web<br/>(Blazor Interactive Server<br/>HttpOnly Cookie + Scoped IUserSession)"]
    BUS["QLBanHang.Backend.BUS<br/>(AuthGuard + Business Services<br/>+ ChatAssistantBUS)"]
    DAL["QLBanHang.Backend.DAL<br/>(DbHelper + 12 Repositories<br/>ADO.NET • SqlParameter • SqlTransaction)"]
    DB[("SQL Server<br/>QLBanHangTapHoa<br/>13 Tables • 3NF")]
    DTO["QLBanHang.Shared.DTO<br/>(13 Entities • ViewModels • IUserSession)"]
    AI["Google Gemini API<br/>(gemini-4-hydrogen<br/>Header: x-goog-api-key)"]

    Web --> BUS
    BUS --> DAL
    DAL --> DB
    BUS -.->|"HTTPS (AI-First)"| AI
    DTO -.-> Web
    DTO -.-> BUS
    DTO -.-> DAL
```

### Cấu trúc thư mục thực tế

```text
QLBanHangTapHoa/
├── QLBanHangTapHoa.sln
├── README.md
├── .gitignore
├── assets/
│   ├── products/                        # Ảnh sản phẩm & bộ icon danh mục mặc định (_cat_0..4.png)
│   └── unit_conversions.json            # Cấu hình quy đổi đơn vị Lẻ ↔ Thùng theo MaHang
├── database/
│   ├── QLBanHangTapHoa.sql              # Script khởi tạo 13 bảng, ràng buộc & dữ liệu mẫu
│   └── backups/                         # Thư mục lưu tệp sao lưu (.bak) — bị bỏ qua bởi Git
├── docs/
│   └── screenshots/                     # Ảnh chụp giao diện Blazor thực tế (1366×768)
└── src/
    ├── QLBanHang.Shared.DTO/            # net8.0 — 13 Entities, ViewModels, IUserSession (Scoped)
    ├── QLBanHang.Backend.DAL/           # net8.0 — DbHelper & 12 Repository (Microsoft.Data.SqlClient)
    ├── QLBanHang.Backend.BUS/           # net8.0 — PasswordHelper, AuthGuard (DI) & 12 Services
    └── QLBanHang.Web/                   # net8.0 — 17+ màn hình Blazor, Theme CSS, JS Interop, VietQR
```

---

<a id="thu-vien-giao-dien"></a>
## 4. Thư viện Giao diện

Toàn bộ ảnh dưới đây được chụp trực tiếp trên ứng dụng đang chạy ở độ phân giải **1366×768**:

<table>
  <tr>
    <th width="50%">Đăng nhập — Clean Light Mode</th>
    <th width="50%">Đăng nhập — Obsidian Dark Mode</th>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/Blazor_Login_Light.png" alt="Login Light Mode" width="100%" /></td>
    <td width="50%"><img src="docs/screenshots/Blazor_Login_Dark.png" alt="Login Dark Mode" width="100%" /></td>
  </tr>
  <tr>
    <th width="50%">Tổng quan Dashboard — Clean Light Mode</th>
    <th width="50%">Tổng quan Dashboard — Obsidian Dark Mode</th>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/Blazor_Dashboard_Light.png" alt="Dashboard Light Mode" width="100%" /></td>
    <td width="50%"><img src="docs/screenshots/Blazor_Dashboard_Dark.png" alt="Dashboard Dark Mode" width="100%" /></td>
  </tr>
  <tr>
    <th width="50%">Thống kê &amp; Báo cáo doanh thu (Chart.js)</th>
    <th width="50%">Trợ lý Tạp Hóa AI (Hybrid + Offline)</th>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/Blazor_ThongKe.png" alt="Thống kê báo cáo Chart.js" width="100%" /></td>
    <td width="50%"><img src="docs/screenshots/Blazor_ChatAssistant.png" alt="Trợ lý Tạp Hóa AI Chatbox" width="100%" /></td>
  </tr>
</table>

---

<a id="co-so-du-lieu"></a>
## 5. Cơ sở dữ liệu (13 bảng chuẩn 3NF)

- **Thiết kế chuẩn hóa 3NF:** Tách bạch rõ dữ liệu danh mục, chứng từ nghiệp vụ (`HoaDon` / `ChiTietHoaDon`, `PhieuNhap` / `ChiTietPhieuNhap`), sổ quỹ thanh toán (`LichSuThanhToan`), nhật ký đăng nhập và bảng cấu hình động (`CauHinhHeThong`).
- **Toàn vẹn dữ liệu ở tầng DB:** Sử dụng cột tính toán lưu vật lý (`ThanhTien PERSISTED`), chốt giá vốn lịch sử (`ChiTietHoaDon.GiaVon`), cùng các ràng buộc `CHECK` chặt chẽ như `SoLuongTon ≥ 0`, `CongNo ≥ 0`, `SoLuong > 0`, `SoTien > 0`, `CK_HoaDon_ChietKhau (ChietKhau ≤ TongTienHang)` và `CK_HoaDon_GhiNo_BatBuocKH (SoTienDaTra ≥ TongThanhToan OR MaKH IS NOT NULL)`.
- **6 chỉ mục tối ưu hiệu năng truy vấn:**
  - `UX_HangHoa_MaVach` *(Filtered Unique trên `HangHoa.MaVach`)* • `IX_HangHoa_TenHang` *(Tìm kiếm tên hàng)*
  - `UX_KhachHang_SDT` *(Filtered Unique trên `KhachHang.SoDienThoai`)*
  - `IX_HoaDon_NgayLap_TrangThai` • `IX_PhieuNhap_NgayNhap_TrangThai` • `IX_LichSuThanhToan_ThoiGian`

<details>
  <summary><strong>Xem chi tiết danh sách 13 bảng trong CSDL <code>QLBanHangTapHoa</code></strong></summary>

  | STT | Tên bảng | Khóa chính | Vai trò chính |
  |---:|---|---|---|
  | 1 | `NguoiDung` | `MaND` | Lưu tài khoản, `MatKhauHash`, `Salt`, `VaiTro`, `TrangThai`, `SoLanSai` |
  | 2 | `LichSuDangNhap` | `MaLS` | Nhật ký đăng nhập (thời gian, địa chỉ IP, thiết bị/trình duyệt) |
  | 3 | `LoaiHang` | `MaLoai` | Nhóm/loại hàng hóa (`TenLoai UNIQUE`, hỗ trợ xóa mềm) |
  | 4 | `DonViTinh` | `MaDVT` | Đơn vị tính gốc (`TenDVT UNIQUE`, hỗ trợ xóa mềm) |
  | 5 | `HangHoa` | `MaHang` | Danh mục sản phẩm, mã vạch, giá nhập, giá bán, tồn kho, tồn tối thiểu |
  | 6 | `KhachHang` | `MaKH` | Thông tin khách hàng, SĐT, công nợ hiện tại |
  | 7 | `NhaCungCap` | `MaNCC` | Thông tin nhà cung cấp, công nợ phải trả |
  | 8 | `HoaDon` | `SoHD` | Đầu phiếu bán hàng (`HDyyyyMMdd0001`), chiết khấu, đã trả, trạng thái |
  | 9 | `ChiTietHoaDon` | `(SoHD, MaHang)` | Chi tiết bán hàng, chốt `GiaVon`, cột tính toán `ThanhTien PERSISTED` |
  | 10 | `PhieuNhap` | `MaPN` | Đầu phiếu nhập kho (`PNyyyyMMdd0001`), NCC, tổng tiền, đã trả |
  | 11 | `ChiTietPhieuNhap` | `(MaPN, MaHang)` | Chi tiết nhập hàng, giá nhập, cột tính toán `ThanhTien PERSISTED` |
  | 12 | `LichSuThanhToan` | `MaTT` | Sổ quỹ `Thu` / `Chi` cho Khách hàng, NCC và giao dịch khác |
  | 13 | `CauHinhHeThong` | `KhoaCauHinh` | Lưu thông tin tiệm, khổ giấy, hạn nợ, VietQR, giao diện, âm thanh & cấu hình AI |

</details>

---

<a id="bao-mat-phan-quyen"></a>
## 6. Bảo mật & Phân quyền (RBAC)

- **Băm mật khẩu có Salt:** Công thức `SHA-256(plainPassword + salt)` chuyển sang chuỗi hex 64 ký tự chữ thường (UTF-8); tạo salt ngẫu nhiên mới khi thêm tài khoản, đặt lại hoặc đổi mật khẩu.
- **Chống dò mật khẩu (Brute-force):** Tự động khóa tài khoản (`TrangThai = 0`) sau **5 lần nhập sai liên tiếp** và ghi nhật ký `LichSuDangNhap` (IP thực từ `HttpContext` & User-Agent).
- **Quản lý phiên Web an toàn (NFR-06):** Sử dụng **HttpOnly Cookie Authentication** kết hợp `IUserSession` đăng ký `Scoped` (tuyệt đối không dùng biến `static` gây ghi đè quyền giữa nhiều trình duyệt).
- **Phân quyền kép (Frontend + Backend):** Kiểm tra đồng thời tại `[Authorize(Roles = "ChuCuaHang")]` (ẩn menu & chặn truy cập URL trực tiếp) và tại **`AuthGuard`** trong mọi Service thuộc tầng `BUS` (bao gồm cả ngữ cảnh SQL gửi cho Trợ lý AI).
- **Chống SQL Injection & đảm bảo nguyên tử:** 100% truy vấn trong `DAL` sử dụng **`SqlParameter`**; các thao tác thanh toán, hủy hóa đơn, nhập kho, thu/trả nợ đều bọc trong **`SqlTransaction`**.
- **Bảo vệ khóa Gemini API:** Nạp ưu tiên từ **CSDL** → **`.NET User Secrets` / biến môi trường (`AiSettings__ApiKey` hoặc `GEMINI_API_KEY`)**; gửi qua HTTP header `x-goog-api-key` (không gắn lên URL) và không bao giờ trả chuỗi key gốc ra giao diện Web.

### Tài khoản mẫu & Phạm vi quyền

| Tên đăng nhập | Mật khẩu | Vai trò | Phạm vi quyền |
|---|---|---|---|
| `admin` | `admin123` | `ChuCuaHang` | Toàn quyền: Bán hàng, Nhập kho, Xóa mềm / Hủy phiếu, Công nợ & Thu Chi, Thống kê báo cáo, Quản lý tài khoản, Nhật ký đăng nhập, Cấu hình & Sao lưu/Phục hồi |
| `nv01` | `nv123` | `NhanVien` | Bán hàng POS, Tra cứu & In lại hóa đơn, Nhập hàng, Lịch sử nhập, Thêm/Sửa danh mục, Đổi mật khẩu *(ẩn menu & chặn URL/BUS/Chatbox đối với dữ liệu tài chính & công nợ)* |

---

<a id="cai-dat-su-dung"></a>
## 7. Hướng dẫn cài đặt & Phím tắt POS

### Yêu cầu môi trường
- **.NET 8.0 SDK** (`dotnet --version` ≥ `8.0`)
- **SQL Server** (2017 / 2019 / 2022 hoặc SQL Server Express)

### Các bước cài đặt & chạy cục bộ

1. **Clone mã nguồn:**
   ```powershell
   git clone https://github.com/tp112207-cloud/QLBanHangTapHoa.git
   cd QLBanHangTapHoa
   ```

2. **Khởi tạo cơ sở dữ liệu:**  
   Mở SQL Server Management Studio (SSMS) và thực thi toàn bộ script `database/QLBanHangTapHoa.sql` để tạo CSDL `QLBanHangTapHoa` (13 bảng + dữ liệu mẫu).

3. **Cấu hình chuỗi kết nối & Gemini API Key (tùy chọn):**  
   Chỉnh `ConnectionStrings:QLBanHangConnection` trong `src/QLBanHang.Web/appsettings.json` cho khớp máy chủ SQL Server của bạn:
   ```json
   {
     "ConnectionStrings": {
       "QLBanHangConnection": "Data Source=YOUR_SQL_SERVER;Initial Catalog=QLBanHangTapHoa;User ID=YOUR_USER;Password=YOUR_PASSWORD;TrustServerCertificate=True;"
     },
     "AiSettings": {
       "ApiKey": "",
       "Model": "gemini-4-hydrogen"
     }
   }
   ```
   *(Tùy chọn — bảo mật khuyến nghị)* Nạp Gemini API Key bằng `.NET User Secrets` khi chạy local (không ghi trực tiếp vào `appsettings.json`):
   ```powershell
   dotnet user-secrets set "AiSettings:ApiKey" "<YOUR_GEMINI_API_KEY>" --project src/QLBanHang.Web
   ```
   *(Khi triển khai server, dùng biến môi trường `AiSettings__ApiKey` hoặc `GEMINI_API_KEY`.)*

4. **Biên dịch & khởi chạy ứng dụng:**
   ```powershell
   dotnet build QLBanHangTapHoa.sln
   dotnet run --project src/QLBanHang.Web --urls "http://localhost:5188"
   ```
   Mở trình duyệt tại: **http://localhost:5188**

### Bảng phím tắt màn hình Bán hàng POS (`/pos`)

| Phím tắt | Chức năng |
|---|---|
| `F2` | Đưa con trỏ vào ô quét mã vạch / tìm nhanh hàng hóa |
| `F9` | Lưu thanh toán hóa đơn |
| `F10` | Lưu thanh toán & mở xem trước / in hóa đơn nhiệt K58 / K80 |
| `ESC` | Tạo đơn hàng mới trên tab hiện tại |
