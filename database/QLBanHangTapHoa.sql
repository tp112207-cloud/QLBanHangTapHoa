-- ============================================================================
-- SCRIPT KHOI TAO CSDL: QUAN LY BAN HANG CUA HANG TAP HOA
-- Server mac dinh: DESKTOP-37AEKKU | Database: QLBanHangTapHoa
-- Cong thuc mat khau: SHA256(plainPassword + Salt) dang hex 64 ky tu chu thuong
-- ============================================================================

IF DB_ID(N'QLBanHangTapHoa') IS NULL
BEGIN
    CREATE DATABASE QLBanHangTapHoa;
END
GO

USE QLBanHangTapHoa;
GO

-- 1. Bang NguoiDung
IF OBJECT_ID(N'dbo.NguoiDung', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NguoiDung
    (
        MaND        INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenDangNhap VARCHAR(50)       NOT NULL UNIQUE,
        MatKhauHash VARCHAR(64)       NOT NULL,
        Salt        VARCHAR(64)       NOT NULL,
        HoTen       NVARCHAR(100)     NOT NULL,
        VaiTro      NVARCHAR(20)      NOT NULL CHECK (VaiTro IN (N'ChuCuaHang', N'NhanVien')),
        NgayTao     DATETIME          NOT NULL DEFAULT GETDATE(),
        TrangThai   BIT               NOT NULL DEFAULT 1,
        SoLanSai    INT               NOT NULL DEFAULT 0 CHECK (SoLanSai >= 0)
    );
END
GO

-- 2. Bang LichSuDangNhap
IF OBJECT_ID(N'dbo.LichSuDangNhap', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LichSuDangNhap
    (
        MaLS       BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaND       INT                  NOT NULL FOREIGN KEY REFERENCES dbo.NguoiDung(MaND),
        DiaChiIP   VARCHAR(45)          NULL,
        TenThietBi NVARCHAR(100)        NULL,
        ThoiGian   DATETIME             NOT NULL DEFAULT GETDATE()
    );
END
GO

-- 3. Bang LoaiHang
IF OBJECT_ID(N'dbo.LoaiHang', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LoaiHang
    (
        MaLoai    INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenLoai   NVARCHAR(100)     NOT NULL UNIQUE,
        MoTa      NVARCHAR(255)     NULL,
        TrangThai BIT               NOT NULL DEFAULT 1
    );
END
GO

-- 4. Bang DonViTinh
IF OBJECT_ID(N'dbo.DonViTinh', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DonViTinh
    (
        MaDVT     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenDVT    NVARCHAR(50)      NOT NULL UNIQUE,
        TrangThai BIT               NOT NULL DEFAULT 1
    );
END
GO

-- 5. Bang HangHoa
IF OBJECT_ID(N'dbo.HangHoa', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HangHoa
    (
        MaHang      VARCHAR(20)   NOT NULL PRIMARY KEY,
        MaVach      VARCHAR(50)   NULL,
        TenHang     NVARCHAR(150) NOT NULL,
        MaLoai      INT           NOT NULL FOREIGN KEY REFERENCES dbo.LoaiHang(MaLoai),
        MaDVT       INT           NOT NULL FOREIGN KEY REFERENCES dbo.DonViTinh(MaDVT),
        GiaNhap     DECIMAL(18,0) NOT NULL DEFAULT 0 CHECK (GiaNhap >= 0),
        GiaBan      DECIMAL(18,0) NOT NULL DEFAULT 0 CHECK (GiaBan >= 0),
        SoLuongTon  INT           NOT NULL DEFAULT 0 CHECK (SoLuongTon >= 0),
        TonToiThieu INT           NOT NULL DEFAULT 5 CHECK (TonToiThieu >= 0),
        TrangThai   BIT           NOT NULL DEFAULT 1
    );

    CREATE UNIQUE NONCLUSTERED INDEX UX_HangHoa_MaVach
        ON dbo.HangHoa(MaVach)
        WHERE MaVach IS NOT NULL;
END
GO

-- 6. Bang KhachHang
IF OBJECT_ID(N'dbo.KhachHang', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KhachHang
    (
        MaKH        INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        HoTen       NVARCHAR(100)     NOT NULL,
        SoDienThoai VARCHAR(15)       NULL,
        DiaChi      NVARCHAR(255)     NULL,
        GhiChu      NVARCHAR(255)     NULL,
        CongNo      DECIMAL(18,0)     NOT NULL DEFAULT 0 CHECK (CongNo >= 0),
        TrangThai   BIT               NOT NULL DEFAULT 1
    );

    CREATE UNIQUE NONCLUSTERED INDEX UX_KhachHang_SDT
        ON dbo.KhachHang(SoDienThoai)
        WHERE SoDienThoai IS NOT NULL;
END
GO

-- 7. Bang NhaCungCap
IF OBJECT_ID(N'dbo.NhaCungCap', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NhaCungCap
    (
        MaNCC       INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenNCC      NVARCHAR(150)     NOT NULL,
        SoDienThoai VARCHAR(15)       NULL,
        DiaChi      NVARCHAR(255)     NULL,
        GhiChu      NVARCHAR(255)     NULL,
        CongNo      DECIMAL(18,0)     NOT NULL DEFAULT 0 CHECK (CongNo >= 0),
        TrangThai   BIT               NOT NULL DEFAULT 1
    );
END
GO

-- 8. Bang HoaDon
IF OBJECT_ID(N'dbo.HoaDon', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HoaDon
    (
        SoHD          VARCHAR(20)   NOT NULL PRIMARY KEY,
        NgayLap       DATETIME      NOT NULL DEFAULT GETDATE(),
        MaND          INT           NOT NULL FOREIGN KEY REFERENCES dbo.NguoiDung(MaND),
        MaKH          INT           NULL FOREIGN KEY REFERENCES dbo.KhachHang(MaKH),
        TongTienHang  DECIMAL(18,0) NOT NULL DEFAULT 0 CHECK (TongTienHang >= 0),
        ChietKhau     DECIMAL(18,0) NOT NULL DEFAULT 0 CHECK (ChietKhau >= 0),
        TongThanhToan DECIMAL(18,0) NOT NULL DEFAULT 0 CHECK (TongThanhToan >= 0),
        SoTienDaTra   DECIMAL(18,0) NOT NULL DEFAULT 0 CHECK (SoTienDaTra >= 0),
        TrangThai     NVARCHAR(20)  NOT NULL DEFAULT N'Hiệu lực' CHECK (TrangThai IN (N'Hiệu lực', N'Đã hủy')),
        GhiChu        NVARCHAR(255) NULL,
        CONSTRAINT CK_HoaDon_ChietKhau CHECK (ChietKhau <= TongTienHang),
        CONSTRAINT CK_HoaDon_GhiNo_BatBuocKH CHECK (SoTienDaTra >= TongThanhToan OR MaKH IS NOT NULL)
    );
END
GO

-- 9. Bang ChiTietHoaDon
IF OBJECT_ID(N'dbo.ChiTietHoaDon', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChiTietHoaDon
    (
        SoHD      VARCHAR(20)   NOT NULL FOREIGN KEY REFERENCES dbo.HoaDon(SoHD),
        MaHang    VARCHAR(20)   NOT NULL FOREIGN KEY REFERENCES dbo.HangHoa(MaHang),
        SoLuong   INT           NOT NULL CHECK (SoLuong > 0),
        GiaBan    DECIMAL(18,0) NOT NULL CHECK (GiaBan >= 0),
        GiaVon    DECIMAL(18,0) NOT NULL CHECK (GiaVon >= 0),
        ThanhTien AS (CONVERT(DECIMAL(18,0), SoLuong) * GiaBan) PERSISTED,
        PRIMARY KEY (SoHD, MaHang)
    );
END
GO

-- 10. Bang PhieuNhap
IF OBJECT_ID(N'dbo.PhieuNhap', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PhieuNhap
    (
        MaPN        VARCHAR(20)   NOT NULL PRIMARY KEY,
        NgayNhap    DATETIME      NOT NULL DEFAULT GETDATE(),
        MaNCC       INT           NOT NULL FOREIGN KEY REFERENCES dbo.NhaCungCap(MaNCC),
        MaND        INT           NOT NULL FOREIGN KEY REFERENCES dbo.NguoiDung(MaND),
        TongTien    DECIMAL(18,0) NOT NULL DEFAULT 0 CHECK (TongTien >= 0),
        SoTienDaTra DECIMAL(18,0) NOT NULL DEFAULT 0 CHECK (SoTienDaTra >= 0),
        TrangThai   NVARCHAR(20)  NOT NULL DEFAULT N'Hiệu lực' CHECK (TrangThai IN (N'Hiệu lực', N'Đã hủy')),
        GhiChu      NVARCHAR(255) NULL
    );
END
GO

-- 11. Bang ChiTietPhieuNhap
IF OBJECT_ID(N'dbo.ChiTietPhieuNhap', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChiTietPhieuNhap
    (
        MaPN      VARCHAR(20)   NOT NULL FOREIGN KEY REFERENCES dbo.PhieuNhap(MaPN),
        MaHang    VARCHAR(20)   NOT NULL FOREIGN KEY REFERENCES dbo.HangHoa(MaHang),
        SoLuong   INT           NOT NULL CHECK (SoLuong > 0),
        GiaNhap   DECIMAL(18,0) NOT NULL CHECK (GiaNhap >= 0),
        ThanhTien AS (CONVERT(DECIMAL(18,0), SoLuong) * GiaNhap) PERSISTED,
        PRIMARY KEY (MaPN, MaHang)
    );
END
GO

-- 12. Bang LichSuThanhToan
IF OBJECT_ID(N'dbo.LichSuThanhToan', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LichSuThanhToan
    (
        MaTT            BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaPhieuLienQuan VARCHAR(20)          NULL,
        LoaiDoiTuong    NVARCHAR(20)         NOT NULL CHECK (LoaiDoiTuong IN (N'KhachHang', N'NhaCungCap', N'Khac')),
        MaKH            INT                  NULL FOREIGN KEY REFERENCES dbo.KhachHang(MaKH),
        MaNCC           INT                  NULL FOREIGN KEY REFERENCES dbo.NhaCungCap(MaNCC),
        MaND            INT                  NOT NULL FOREIGN KEY REFERENCES dbo.NguoiDung(MaND),
        SoTien          DECIMAL(18,0)        NOT NULL CHECK (SoTien > 0),
        LoaiGiaoDich    NVARCHAR(10)         NOT NULL CHECK (LoaiGiaoDich IN (N'Thu', N'Chi')),
        GhiChu          NVARCHAR(255)        NULL,
        ThoiGian        DATETIME             NOT NULL DEFAULT GETDATE()
    );
END
GO

-- 13. Bang CauHinhHeThong
IF OBJECT_ID(N'dbo.CauHinhHeThong', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CauHinhHeThong
    (
        KhoaCauHinh VARCHAR(50)   NOT NULL PRIMARY KEY,
        GiaTri      NVARCHAR(255) NOT NULL,
        MoTa        NVARCHAR(255) NULL
    );
END
GO

-- ============================================================================
-- SEED DATA CHUAN
-- ============================================================================

IF NOT EXISTS (SELECT 1 FROM dbo.NguoiDung WHERE TenDangNhap = 'admin')
BEGIN
    INSERT INTO dbo.NguoiDung (TenDangNhap, MatKhauHash, Salt, HoTen, VaiTro, TrangThai, SoLanSai)
    VALUES
    ('admin', '341e2734ca06e79796bb10ecdb9e51422cfc4c67af4b506d6a184bf2c51851fc', 'SALT_ADMIN_01', N'Trần Thanh Trúc (Chủ)', N'ChuCuaHang', 1, 0);
END
IF NOT EXISTS (SELECT 1 FROM dbo.NguoiDung WHERE TenDangNhap = 'nv01')
BEGIN
    INSERT INTO dbo.NguoiDung (TenDangNhap, MatKhauHash, Salt, HoTen, VaiTro, TrangThai, SoLanSai)
    VALUES
    ('nv01', '9278643b145171b1cf102ad4ff5e1346a8249a14f5e979f67aefa13d8618dc5a', 'SALT_NV_01', N'Nhân viên bán hàng 01', N'NhanVien', 1, 0);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.LoaiHang)
BEGIN
    INSERT INTO dbo.LoaiHang (TenLoai, MoTa, TrangThai) VALUES
    (N'Nước giải khát', N'Nước ngọt, nước suối, trà đóng chai', 1),
    (N'Mì gói & Thực phẩm khô', N'Mì ăn liền, phở gói, bún khô', 1),
    (N'Sữa & Bánh kẹo', N'Sữa hộp, bánh quy, kẹo các loại', 1),
    (N'Gia vị & Nhu yếu phẩm', N'Dầu ăn, nước mắm, bột ngọt, bột giặt', 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.DonViTinh)
BEGIN
    INSERT INTO dbo.DonViTinh (TenDVT, TrangThai) VALUES
    (N'Chai', 1), (N'Lon', 1), (N'Gói', 1), (N'Hộp', 1), (N'Thùng', 1), (N'Lốc', 1), (N'Cái', 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.HangHoa)
BEGIN
    INSERT INTO dbo.HangHoa (MaHang, MaVach, TenHang, MaLoai, MaDVT, GiaNhap, GiaBan, SoLuongTon, TonToiThieu, TrangThai) VALUES
    ('HH001', '8934588012112', N'Nước ngọt Coca-Cola 330ml', 1, 2, 7500, 10000, 48, 10, 1),
    ('HH002', '8934563138165', N'Mì Hảo Hảo Tôm Chua Cay', 2, 3, 3500, 4500, 120, 20, 1),
    ('HH003', '8934673100124', N'Sữa tươi Vinamilk có đường 180ml', 3, 4, 6800, 8500, 36, 12, 1),
    ('HH004', '8934988010018', N'Nước mắm Nam Ngư 750ml', 4, 1, 36000, 42000, 15, 5, 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.KhachHang)
BEGIN
    INSERT INTO dbo.KhachHang (HoTen, SoDienThoai, DiaChi, GhiChu, CongNo, TrangThai) VALUES
    (N'Nguyễn Văn An', '0901234567', N'Ấp 1, Ninh Kiều', N'Khách quen gần nhà', 0, 1),
    (N'Lê Thị Bình', '0912345678', N'Đường Nguyễn Văn Cừ', N'Hay mua thùng mì, nước ngọt', 0, 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.NhaCungCap)
BEGIN
    INSERT INTO dbo.NhaCungCap (TenNCC, SoDienThoai, DiaChi, GhiChu, CongNo, TrangThai) VALUES
    (N'Đại lý Phân phối Miền Tây', '02923888999', N'KCN Trà Nóc, Cần Thơ', N'Giao hàng thứ 2 và thứ 5', 0, 1),
    (N'NPP Thực phẩm Cần Thơ', '02923777666', N'Cái Răng, Cần Thơ', N'Chuyên mì gói, gia vị', 0, 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.CauHinhHeThong)
BEGIN
    INSERT INTO dbo.CauHinhHeThong (KhoaCauHinh, GiaTri, MoTa) VALUES
    ('TenCuaHang', N'Tạp Hóa Thanh Trúc', N'Tên cửa hàng in trên hóa đơn K58/K80'),
    ('DiaChiCuaHang', N'Cần Thơ', N'Địa chỉ cửa hàng in trên hóa đơn'),
    ('KhoGiayMacDinh', N'K80', N'Khổ giấy in mặc định (K58 hoặc K80)'),
    ('HanNoQuaHanNgay', N'30', N'Số ngày quy định cảnh báo nợ quá hạn (mặc định 30 ngày)');
END
GO
