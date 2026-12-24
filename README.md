# Hệ thống Quản lý Bán hàng — TẠP HÓA THANH TRÚC (.NET 8 Blazor)

Ứng dụng Web cục bộ **ASP.NET Core Blazor (.NET 8, Interactive Server)** sử dụng kiến trúc 3 tầng tách biệt rõ ràng giữa **Web UI**, **Backend (BUS + DAL)**, **Shared DTO** và **SQL Server (`Microsoft.Data.SqlClient`)**.

## 1. Kiến trúc hệ thống

```text
QLBanHangTapHoa/
├── QLBanHangTapHoa.sln
├── assets/
│   ├── products/                        # Ảnh sản phẩm gốc & ảnh phân loại mặc định (_cat_0..4.png)
│   └── unit_conversions.json            # Cấu hình quy đổi đơn vị Lẻ ↔ Thùng theo MaHang
├── database/
│   ├── QLBanHangTapHoa.sql              # Script khởi tạo 13 bảng + dữ liệu mẫu (giữ nguyên 100%)
│   └── backups/                         # Thư mục lưu file sao lưu (.bak)
├── docs/screenshots/                    # Ảnh nghiệm thu giao diện Blazor 1366x768
└── src/
    ├── QLBanHang.Shared.DTO/            # net8.0 — 13 Entities, ViewModels, IUserSession (Scoped)
    ├── QLBanHang.Backend.DAL/           # net8.0 — DbHelper + 12 Repository (Microsoft.Data.SqlClient, 100% SqlParameter)
    ├── QLBanHang.Backend.BUS/           # net8.0 — Nghiệp vụ, SHA-256+Salt, AuthGuard (DI), UnitConversionBUS, ChatAssistantBUS
    └── QLBanHang.Web/                   # net8.0 — ASP.NET Core Blazor Interactive Server UI (Light & Obsidian Dark)
```

### Nguyên tắc phụ thuộc & bảo mật (NFR-06, NFR-08)
- `QLBanHang.Shared.DTO`: Không phụ thuộc project nào.
- `QLBanHang.Backend.DAL`: Chỉ reference `QLBanHang.Shared.DTO`, `Microsoft.Data.SqlClient`, `Microsoft.Extensions.Configuration.Abstractions`.
- `QLBanHang.Backend.BUS`: Chỉ reference `QLBanHang.Shared.DTO` và `QLBanHang.Backend.DAL`.
- `QLBanHang.Web`: Chỉ reference `QLBanHang.Shared.DTO` và `QLBanHang.Backend.BUS` (không tham chiếu `DAL`, không chứa SQL).
- **Xác thực & Phiên Web:** Sử dụng **Cookie Authentication** (`HttpOnly`) kết hợp `IUserSession` đăng ký `Scoped` (không dùng biến `static`), truyền vào `AuthGuard` qua Dependency Injection. Mật khẩu mã hóa `SHA256(plainPassword + salt)` hex 64 ký tự chữ thường; khóa tự động sau 5 lần nhập sai liên tiếp và ghi nhật ký `LichSuDangNhap`.

## 2. Cấu hình kết nối SQL Server

Chuỗi kết nối được cấu hình tại `src/QLBanHang.Web/appsettings.json` (`ConnectionStrings:QLBanHangConnection`) và nạp vào `DbHelper` qua `IConfiguration`:
```json
{
  "ConnectionStrings": {
    "QLBanHangConnection": "Data Source=DESKTOP-37AEKKU;Initial Catalog=QLBanHangTapHoa;User ID=sa;Password=123456;TrustServerCertificate=True;"
  }
}
```
Nếu triển khai trên máy mới chưa có CSDL, mở SQL Server Management Studio (SSMS) và thực thi `database/QLBanHangTapHoa.sql`.

## 3. Biên dịch & Chạy ứng dụng (.NET 8)

```powershell
# Biên dịch toàn bộ Solution (DTO, DAL, BUS, Web)
dotnet build QLBanHangTapHoa.sln

# Khởi chạy ứng dụng Web cục bộ
dotnet run --project src/QLBanHang.Web --urls "http://localhost:5188"
```
Truy cập trình duyệt tại: **http://localhost:5188**

## 4. Tài khoản mẫu & Phân quyền

| Tên đăng nhập | Mật khẩu | Vai trò | Phạm vi quyền |
|---|---|---|---|
| `admin` | `admin123` | `ChuCuaHang` | Toàn quyền: Bán hàng, Nhập hàng, Xóa mềm/Hủy phiếu, Công nợ & Thu Chi, Thống kê, Quản trị tài khoản, Lịch sử đăng nhập, Cấu hình & Sao lưu/Phục hồi |
| `nv01` | `nv123` | `NhanVien` | Bán hàng POS, Tra cứu & In lại hóa đơn, Nhập hàng, Lịch sử nhập, Thêm/Sửa danh mục, Đổi mật khẩu (bị ẩn menu & chặn trực tiếp URL/BUS/Chatbox đối với dữ liệu tài chính) |

## 5. Phím tắt màn hình Bán hàng POS (`/pos`)
- `F2`: Focus vào ô quét mã vạch / tìm nhanh hàng hóa
- `F9`: Lưu thanh toán hóa đơn
- `F10`: Lưu thanh toán & Xem trước / In hóa đơn nhiệt K58/K80
- `ESC`: Tạo đơn hàng mới trên tab hiện tại

## 6. Tính năng nổi bật
- **2 chế độ giao diện:** Clean Light (mặc định) & Obsidian Dark (đồng bộ `CauHinhHeThong` + `localStorage`), font `Be Vietnam Pro` + `tabular-nums`, Spotlight Card, Border Beam, Number Ticker, Web Audio API `SoundFX`.
- **POS thực tế:** Treo tối đa 6 đơn song song, lưới sản phẩm gọn 4×4 kèm lọc "Không mã vạch", đổi nhanh `Lẻ ↔ Thùng` ngay trên giỏ hàng, 3 phương thức thanh toán (`Tiền mặt`, `Chuyển khoản` VietQR động, `Ghi nợ` khóa F9/F10 khi là Khách lẻ), in hóa đơn nhiệt K58/K80 bằng `@media print`.
- **Thống kê & Báo cáo:** Biểu đồ Chart.js (có Canvas 2D fallback khi offline), xuất báo cáo `.csv` (UTF-8 BOM chuẩn tiếng Việt Excel), in báo cáo.
- **Trợ lý AI Chatbox:** Giao tiếp thân thiện, tính nhẩm an toàn (`1+1=?`, `45k + 12k`), tra giá/tồn kho/hàng sắp hết, kiểm soát phân quyền nghiêm ngặt qua `AuthGuard`, tùy chọn mở rộng Gemini REST API (header `x-goog-api-key`).

## 7. Giao diện minh họa (ASP.NET Core Blazor .NET 8 — 1366×768)

| Màn hình | Ảnh chụp |
|---|---|
| Đăng nhập (Clean Light) | ![Login Light](docs/screenshots/Blazor_Login_Light.png) |
| Đăng nhập (Obsidian Dark) | ![Login Dark](docs/screenshots/Blazor_Login_Dark.png) |
| Tổng quan Dashboard (Clean Light) | ![Dashboard Light](docs/screenshots/Blazor_Dashboard_Light.png) |
| Tổng quan Dashboard (Obsidian Dark) | ![Dashboard Dark](docs/screenshots/Blazor_Dashboard_Dark.png) |
| Bán hàng tại quầy POS (4×4, Treo đơn, Lẻ/Thùng) | ![POS](docs/screenshots/Blazor_POS.png) |
| Thống kê & Báo cáo doanh thu (Chart.js) | ![ThongKe](docs/screenshots/Blazor_ThongKe.png) |
| Trợ lý AI Chatbox | ![ChatAssistant](docs/screenshots/Blazor_ChatAssistant.png) |
