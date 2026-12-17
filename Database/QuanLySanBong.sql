/* ============================================================================
   ĐỒ ÁN MÔN HỌC CÔNG NGHỆ XML
   ĐỀ TÀI: ỨNG DỤNG CÔNG NGHỆ XML QUẢN LÝ SÂN BÓNG ĐÁ
   FILE SCRIPT CƠ SỞ DỮ LIỆU: QuanLySanBong.sql
   HỆ QUẢN TRỊ: Microsoft SQL Server
   ----------------------------------------------------------------------------
   LƯU Ý AN TOÀN DỮ LIỆU:
   - Script này KHÔNG tự động xóa cơ sở dữ liệu hay dữ liệu hiện có khi chạy lại.
   - Các lệnh tạo database, tạo bảng và chèn dữ liệu mẫu đều kiểm tra tồn tại trước.
   - CHỈ KHI bạn muốn xóa trắng toàn bộ CSDL để cài đặt lại từ đầu, hãy tự chạy
     đoạn lệnh bên dưới (bỏ dấu chú thích) trước khi chạy phần còn lại:
       -- USE master;
       -- GO
       -- IF DB_ID(N'QuanLySanBong') IS NOT NULL
       -- BEGIN
       --     ALTER DATABASE QuanLySanBong SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
       --     DROP DATABASE QuanLySanBong;
       -- END
       -- GO
   ============================================================================ */

SET NOCOUNT ON;
GO

-- 1. Tạo cơ sở dữ liệu nếu chưa tồn tại
IF DB_ID(N'QuanLySanBong') IS NULL
BEGIN
    CREATE DATABASE QuanLySanBong;
END
GO

USE QuanLySanBong;
GO

/* ============================================================================
   2. TẠO 7 BẢNG DỮ LIỆU CHÍNH CÙNG KHÓA CHÍNH, KHÓA NGOẠI VÀ RÀNG BUỘC
   ============================================================================ */

-- Bảng 1: TaiKhoan (Quản lý tài khoản Admin / Quản lý / Nhân viên)
IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TaiKhoan (
        MaTaiKhoan  INT IDENTITY(1,1) NOT NULL,
        TenDangNhap NVARCHAR(50)      NOT NULL,
        MatKhau     NVARCHAR(100)     NOT NULL, -- Mật khẩu đăng nhập tài khoản
        HoTen       NVARCHAR(100)     NOT NULL,
        SoDienThoai VARCHAR(15)       NULL,
        Email       NVARCHAR(100)     NULL,
        VaiTro      NVARCHAR(30)      NOT NULL,
        TrangThai   NVARCHAR(30)      NOT NULL CONSTRAINT DF_TaiKhoan_TrangThai DEFAULT (N'Hoạt động'),

        CONSTRAINT PK_TaiKhoan PRIMARY KEY (MaTaiKhoan),
        CONSTRAINT UQ_TaiKhoan_TenDangNhap UNIQUE (TenDangNhap),
        CONSTRAINT CK_TaiKhoan_VaiTro CHECK (VaiTro IN (N'Admin', N'Quản lý', N'Nhân viên')),
        CONSTRAINT CK_TaiKhoan_TrangThai CHECK (TrangThai IN (N'Hoạt động', N'Tạm khóa'))
    );
END
ELSE
BEGIN
    -- Đảm bảo ràng buộc CK_TaiKhoan_VaiTro hỗ trợ đủ 3 vai trò Admin / Quản lý / Nhân viên khi chạy lại script
    IF EXISTS (
        SELECT 1 FROM sys.check_constraints
        WHERE name = N'CK_TaiKhoan_VaiTro'
          AND parent_object_id = OBJECT_ID(N'dbo.TaiKhoan')
          AND definition NOT LIKE N'%Admin%'
    )
    BEGIN
        ALTER TABLE dbo.TaiKhoan DROP CONSTRAINT CK_TaiKhoan_VaiTro;
        ALTER TABLE dbo.TaiKhoan ADD CONSTRAINT CK_TaiKhoan_VaiTro CHECK (VaiTro IN (N'Admin', N'Quản lý', N'Nhân viên'));
    END
END
GO

-- Bảng 2: SanBong (Quản lý thông tin các sân bóng đá mini)
IF OBJECT_ID(N'dbo.SanBong', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SanBong (
        MaSan         INT IDENTITY(1,1) NOT NULL,
        TenSan        NVARCHAR(100)     NOT NULL,
        LoaiSan       NVARCHAR(30)      NOT NULL,
        DonGiaTheoGio DECIMAL(18,0)     NOT NULL,
        TrangThai     NVARCHAR(30)      NOT NULL CONSTRAINT DF_SanBong_TrangThai DEFAULT (N'Sẵn sàng'),
        GhiChu        NVARCHAR(255)     NULL,

        CONSTRAINT PK_SanBong PRIMARY KEY (MaSan),
        CONSTRAINT UQ_SanBong_TenSan UNIQUE (TenSan),
        CONSTRAINT CK_SanBong_LoaiSan CHECK (LoaiSan IN (N'Sân 5 người', N'Sân 7 người', N'Sân 11 người')),
        CONSTRAINT CK_SanBong_DonGia CHECK (DonGiaTheoGio > 0),
        CONSTRAINT CK_SanBong_TrangThai CHECK (TrangThai IN (N'Sẵn sàng', N'Đang sử dụng', N'Bảo trì'))
    );
END
GO

-- Bảng 3: KhachHang (Quản lý thông tin khách hàng đặt sân)
IF OBJECT_ID(N'dbo.KhachHang', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KhachHang (
        MaKhachHang INT IDENTITY(1,1) NOT NULL,
        HoTen       NVARCHAR(100)     NOT NULL,
        SoDienThoai VARCHAR(15)       NOT NULL,
        Email       NVARCHAR(100)     NULL,
        DiaChi      NVARCHAR(200)     NULL,
        NgayTao     DATETIME2(0)      NOT NULL CONSTRAINT DF_KhachHang_NgayTao DEFAULT (SYSDATETIME()),

        CONSTRAINT PK_KhachHang PRIMARY KEY (MaKhachHang),
        CONSTRAINT UQ_KhachHang_SoDienThoai UNIQUE (SoDienThoai)
    );
END
GO

-- Bảng 4: PhieuDatSan (Quản lý phiếu đặt sân theo khung giờ)
IF OBJECT_ID(N'dbo.PhieuDatSan', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PhieuDatSan (
        MaDatSan        INT IDENTITY(1,1) NOT NULL,
        MaKhachHang     INT               NOT NULL,
        MaSan           INT               NOT NULL,
        MaTaiKhoan      INT               NOT NULL,
        ThoiGianBatDau  DATETIME2(0)      NOT NULL,
        ThoiGianKetThuc DATETIME2(0)      NOT NULL,
        NgayDat         DATETIME2(0)      NOT NULL CONSTRAINT DF_PhieuDatSan_NgayDat DEFAULT (SYSDATETIME()),
        DonGiaApDung    DECIMAL(18,0)     NOT NULL,
        TienSan         DECIMAL(18,0)     NOT NULL,
        TrangThai       NVARCHAR(30)      NOT NULL CONSTRAINT DF_PhieuDatSan_TrangThai DEFAULT (N'Đã đặt'),
        GhiChu          NVARCHAR(255)     NULL,

        CONSTRAINT PK_PhieuDatSan PRIMARY KEY (MaDatSan),
        CONSTRAINT FK_PhieuDatSan_KhachHang FOREIGN KEY (MaKhachHang) REFERENCES dbo.KhachHang(MaKhachHang),
        CONSTRAINT FK_PhieuDatSan_SanBong   FOREIGN KEY (MaSan)       REFERENCES dbo.SanBong(MaSan),
        CONSTRAINT FK_PhieuDatSan_TaiKhoan  FOREIGN KEY (MaTaiKhoan)  REFERENCES dbo.TaiKhoan(MaTaiKhoan),
        CONSTRAINT CK_PhieuDatSan_ThoiGian  CHECK (ThoiGianKetThuc > ThoiGianBatDau),
        CONSTRAINT CK_PhieuDatSan_DonGia    CHECK (DonGiaApDung > 0),
        CONSTRAINT CK_PhieuDatSan_TienSan   CHECK (TienSan >= 0),
        CONSTRAINT CK_PhieuDatSan_TrangThai CHECK (TrangThai IN (N'Đã đặt', N'Đang đá', N'Hoàn thành', N'Đã hủy'))
    );
END
GO

-- Bảng 5: DichVu (Quản lý các dịch vụ đi kèm tại sân bóng)
IF OBJECT_ID(N'dbo.DichVu', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DichVu (
        MaDichVu   INT IDENTITY(1,1) NOT NULL,
        TenDichVu  NVARCHAR(100)     NOT NULL,
        DonViTinh  NVARCHAR(30)      NOT NULL,
        DonGia     DECIMAL(18,0)     NOT NULL,
        SoLuongTon INT               NOT NULL CONSTRAINT DF_DichVu_SoLuongTon DEFAULT (0),
        TrangThai  NVARCHAR(30)      NOT NULL CONSTRAINT DF_DichVu_TrangThai DEFAULT (N'Đang kinh doanh'),

        CONSTRAINT PK_DichVu PRIMARY KEY (MaDichVu),
        CONSTRAINT UQ_DichVu_TenDichVu UNIQUE (TenDichVu),
        CONSTRAINT CK_DichVu_DonGia CHECK (DonGia >= 0),
        CONSTRAINT CK_DichVu_SoLuongTon CHECK (SoLuongTon >= 0),
        CONSTRAINT CK_DichVu_TrangThai CHECK (TrangThai IN (N'Đang kinh doanh', N'Ngừng kinh doanh'))
    );
END
GO

-- Bảng 6: ChiTietDichVu (Quản lý dịch vụ khách sử dụng trong từng phiếu đặt sân)
IF OBJECT_ID(N'dbo.ChiTietDichVu', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChiTietDichVu (
        MaChiTietDichVu INT IDENTITY(1,1) NOT NULL,
        MaDatSan        INT               NOT NULL,
        MaDichVu        INT               NOT NULL,
        SoLuong         INT               NOT NULL,
        DonGiaApDung    DECIMAL(18,0)     NOT NULL,
        ThanhTien       DECIMAL(18,0)     NOT NULL,

        CONSTRAINT PK_ChiTietDichVu PRIMARY KEY (MaChiTietDichVu),
        CONSTRAINT FK_ChiTietDichVu_PhieuDatSan FOREIGN KEY (MaDatSan) REFERENCES dbo.PhieuDatSan(MaDatSan),
        CONSTRAINT FK_ChiTietDichVu_DichVu      FOREIGN KEY (MaDichVu) REFERENCES dbo.DichVu(MaDichVu),
        CONSTRAINT CK_ChiTietDichVu_SoLuong     CHECK (SoLuong > 0),
        CONSTRAINT CK_ChiTietDichVu_DonGia      CHECK (DonGiaApDung >= 0),
        CONSTRAINT CK_ChiTietDichVu_ThanhTien   CHECK (ThanhTien >= 0)
    );
END
GO

-- Bảng 7: HoaDon (Quản lý hóa đơn thanh toán)
IF OBJECT_ID(N'dbo.HoaDon', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HoaDon (
        MaHoaDon            INT IDENTITY(1,1) NOT NULL,
        MaDatSan            INT               NOT NULL,
        MaTaiKhoan          INT               NOT NULL,
        NgayLap             DATETIME2(0)      NOT NULL CONSTRAINT DF_HoaDon_NgayLap DEFAULT (SYSDATETIME()),
        TienSan             DECIMAL(18,0)     NOT NULL,
        TienDichVu          DECIMAL(18,0)     NOT NULL CONSTRAINT DF_HoaDon_TienDichVu DEFAULT (0),
        GiamGia             DECIMAL(18,0)     NOT NULL CONSTRAINT DF_HoaDon_GiamGia DEFAULT (0),
        TongTien            DECIMAL(18,0)     NOT NULL,
        PhuongThucThanhToan NVARCHAR(50)      NOT NULL CONSTRAINT DF_HoaDon_PTTT DEFAULT (N'Tiền mặt'),
        TrangThaiThanhToan  NVARCHAR(30)      NOT NULL CONSTRAINT DF_HoaDon_TrangThai DEFAULT (N'Đã thanh toán'),

        CONSTRAINT PK_HoaDon PRIMARY KEY (MaHoaDon),
        CONSTRAINT UQ_HoaDon_MaDatSan UNIQUE (MaDatSan),
        CONSTRAINT FK_HoaDon_PhieuDatSan FOREIGN KEY (MaDatSan)   REFERENCES dbo.PhieuDatSan(MaDatSan),
        CONSTRAINT FK_HoaDon_TaiKhoan    FOREIGN KEY (MaTaiKhoan) REFERENCES dbo.TaiKhoan(MaTaiKhoan),
        CONSTRAINT CK_HoaDon_TienSan     CHECK (TienSan >= 0),
        CONSTRAINT CK_HoaDon_TienDichVu  CHECK (TienDichVu >= 0),
        CONSTRAINT CK_HoaDon_GiamGia     CHECK (GiamGia >= 0),
        CONSTRAINT CK_HoaDon_TongTien    CHECK (TongTien >= 0),
        CONSTRAINT CK_HoaDon_PTTT        CHECK (PhuongThucThanhToan IN (N'Tiền mặt', N'Chuyển khoản', N'Ví điện tử')),
        CONSTRAINT CK_HoaDon_TrangThai   CHECK (TrangThaiThanhToan IN (N'Chưa thanh toán', N'Đã thanh toán'))
    );
END
GO

/* ============================================================================
   3. TẠO CHỈ MỤC (INDEX) TỐI ƯU TÌM KIẾM VÀ KIỂM TRA TRÙNG LỊCH
   ============================================================================ */

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PhieuDatSan_San_ThoiGian' AND object_id = OBJECT_ID(N'dbo.PhieuDatSan'))
    CREATE INDEX IX_PhieuDatSan_San_ThoiGian ON dbo.PhieuDatSan (MaSan, ThoiGianBatDau, ThoiGianKetThuc) INCLUDE (TrangThai);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PhieuDatSan_MaKhachHang' AND object_id = OBJECT_ID(N'dbo.PhieuDatSan'))
    CREATE INDEX IX_PhieuDatSan_MaKhachHang ON dbo.PhieuDatSan (MaKhachHang);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_KhachHang_HoTen' AND object_id = OBJECT_ID(N'dbo.KhachHang'))
    CREATE INDEX IX_KhachHang_HoTen ON dbo.KhachHang (HoTen);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChiTietDichVu_MaDatSan' AND object_id = OBJECT_ID(N'dbo.ChiTietDichVu'))
    CREATE INDEX IX_ChiTietDichVu_MaDatSan ON dbo.ChiTietDichVu (MaDatSan);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HoaDon_NgayLap' AND object_id = OBJECT_ID(N'dbo.HoaDon'))
    CREATE INDEX IX_HoaDon_NgayLap ON dbo.HoaDon (NgayLap);
GO

/* ============================================================================
   4. STORED PROCEDURES: KIỂM TRA TRÙNG LỊCH, ĐẶT SÂN AN TOÀN & THỐNG KÊ
   ============================================================================ */

-- 4.1. Kiểm tra xung đột lịch đặt sân
-- Điều kiện xung đột: ThoiGianBatDau_Cu < ThoiGianKetThuc_Moi AND ThoiGianKetThuc_Cu > ThoiGianBatDau_Moi
-- (Không tính các phiếu ở trạng thái N'Đã hủy')
CREATE OR ALTER PROCEDURE dbo.sp_KiemTraTrungLichSan
    @MaSan           INT,
    @ThoiGianBatDau  DATETIME2(0),
    @ThoiGianKetThuc DATETIME2(0),
    @MaDatSanLoaiTru INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.MaDatSan,
        s.TenSan,
        k.HoTen AS TenKhachHang,
        p.ThoiGianBatDau,
        p.ThoiGianKetThuc,
        p.TrangThai
    FROM dbo.PhieuDatSan p
    INNER JOIN dbo.SanBong s   ON p.MaSan = s.MaSan
    INNER JOIN dbo.KhachHang k ON p.MaKhachHang = k.MaKhachHang
    WHERE p.MaSan = @MaSan
      AND p.TrangThai <> N'Đã hủy'
      AND (@MaDatSanLoaiTru IS NULL OR p.MaDatSan <> @MaDatSanLoaiTru)
      AND p.ThoiGianBatDau < @ThoiGianKetThuc
      AND p.ThoiGianKetThuc > @ThoiGianBatDau;
END
GO

-- 4.2. Đặt sân an toàn chống tranh chấp đồng thời (Transaction SERIALIZABLE + UPDLOCK)
CREATE OR ALTER PROCEDURE dbo.sp_DatSanAnToan
    @MaKhachHang     INT,
    @MaSan           INT,
    @MaTaiKhoan      INT,
    @ThoiGianBatDau  DATETIME2(0),
    @ThoiGianKetThuc DATETIME2(0),
    @GhiChu          NVARCHAR(255) = NULL,
    @MaDatSanMoi     INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF (@ThoiGianKetThuc <= @ThoiGianBatDau)
    BEGIN
        RAISERROR(N'Thời gian kết thúc phải lớn hơn thời gian bắt đầu.', 16, 1);
        RETURN;
    END

    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRANSACTION;
    BEGIN TRY
        DECLARE @DonGia DECIMAL(18,0), @TrangThaiSan NVARCHAR(30);

        -- Khóa dòng sân bóng để ngăn 2 nhân viên đặt trùng khung giờ đồng thời
        SELECT @DonGia = DonGiaTheoGio, @TrangThaiSan = TrangThai
        FROM dbo.SanBong WITH (UPDLOCK, HOLDLOCK)
        WHERE MaSan = @MaSan;

        IF @DonGia IS NULL
        BEGIN
            RAISERROR(N'Sân bóng không tồn tại.', 16, 1);
        END

        IF @TrangThaiSan = N'Bảo trì'
        BEGIN
            RAISERROR(N'Sân bóng đang trong trạng thái bảo trì, không thể đặt.', 16, 1);
        END

        IF EXISTS (
            SELECT 1
            FROM dbo.PhieuDatSan WITH (UPDLOCK, HOLDLOCK)
            WHERE MaSan = @MaSan
              AND TrangThai <> N'Đã hủy'
              AND ThoiGianBatDau < @ThoiGianKetThuc
              AND ThoiGianKetThuc > @ThoiGianBatDau
        )
        BEGIN
            RAISERROR(N'Sân đã có phiếu đặt trùng khung giờ. Vui lòng chọn khung giờ hoặc sân khác.', 16, 1);
        END

        DECLARE @SoPhut INT = DATEDIFF(MINUTE, @ThoiGianBatDau, @ThoiGianKetThuc);
        DECLARE @TienSan DECIMAL(18,0) = ROUND((@DonGia * @SoPhut) / 60.0, 0);

        INSERT INTO dbo.PhieuDatSan (
            MaKhachHang, MaSan, MaTaiKhoan,
            ThoiGianBatDau, ThoiGianKetThuc, NgayDat,
            DonGiaApDung, TienSan, TrangThai, GhiChu
        )
        VALUES (
            @MaKhachHang, @MaSan, @MaTaiKhoan,
            @ThoiGianBatDau, @ThoiGianKetThuc, SYSDATETIME(),
            @DonGia, @TienSan, N'Đã đặt', @GhiChu
        );

        SET @MaDatSanMoi = SCOPE_IDENTITY();
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- 4.3. Thống kê doanh thu theo khoảng thời gian
CREATE OR ALTER PROCEDURE dbo.sp_ThongKeDoanhThu
    @TuNgay  DATETIME2(0),
    @DenNgay DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        CAST(NgayLap AS DATE) AS Ngay,
        COUNT(MaHoaDon)       AS SoHoaDon,
        SUM(TienSan)          AS TongTienSan,
        SUM(TienDichVu)       AS TongTienDichVu,
        SUM(GiamGia)          AS TongGiamGia,
        SUM(TongTien)         AS TongDoanhThu
    FROM dbo.HoaDon
    WHERE TrangThaiThanhToan = N'Đã thanh toán'
      AND NgayLap >= @TuNgay
      AND NgayLap <= @DenNgay
    GROUP BY CAST(NgayLap AS DATE)
    ORDER BY Ngay ASC;
END
GO

-- 4.4. Thống kê sân bóng được sử dụng nhiều nhất
CREATE OR ALTER PROCEDURE dbo.sp_ThongKeSanSuDungNhieu
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        s.MaSan,
        s.TenSan,
        s.LoaiSan,
        COUNT(p.MaDatSan) AS SoLuotDat,
        ISNULL(SUM(p.TienSan), 0) AS TongTienSan
    FROM dbo.SanBong s
    LEFT JOIN dbo.PhieuDatSan p
        ON s.MaSan = p.MaSan AND p.TrangThai <> N'Đã hủy'
    GROUP BY s.MaSan, s.TenSan, s.LoaiSan
    ORDER BY SoLuotDat DESC, TongTienSan DESC;
END
GO

-- 4.5. Thống kê dịch vụ được sử dụng nhiều nhất (loại trừ phiếu đã hủy)
CREATE OR ALTER PROCEDURE dbo.sp_ThongKeDichVuSuDungNhieu
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        d.MaDichVu,
        d.TenDichVu,
        d.DonViTinh,
        ISNULL(SUM(CASE WHEN p.MaDatSan IS NOT NULL THEN ct.SoLuong ELSE 0 END), 0)   AS TongSoLuongBan,
        ISNULL(SUM(CASE WHEN p.MaDatSan IS NOT NULL THEN ct.ThanhTien ELSE 0 END), 0) AS TongDoanhThuDichVu
    FROM dbo.DichVu d
    LEFT JOIN dbo.ChiTietDichVu ct ON d.MaDichVu = ct.MaDichVu
    LEFT JOIN dbo.PhieuDatSan p ON ct.MaDatSan = p.MaDatSan AND p.TrangThai <> N'Đã hủy'
    GROUP BY d.MaDichVu, d.TenDichVu, d.DonViTinh
    ORDER BY TongSoLuongBan DESC, TongDoanhThuDichVu DESC;
END
GO

/* ============================================================================
   5. CHÈN DỮ LIỆU MẪU CHUẨN UNICODE (CHỈ CHÈN KHI BẢNG ĐANG TRỐNG)
   Mật khẩu demo (dạng văn bản thường để dễ kiểm thử và chấm bài):
   - admin      => admin123
   - quanly01   => 123456
   - nhanvien01 => 123456
   - nhanvien02 => 123456
   ============================================================================ */

-- 5.1. Dữ liệu bảng TaiKhoan (4 tài khoản demo: 1 Admin, 1 Quản lý, 2 Nhân viên)
IF NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan)
BEGIN
    INSERT INTO dbo.TaiKhoan (TenDangNhap, MatKhau, HoTen, SoDienThoai, Email, VaiTro, TrangThai)
    VALUES
        (N'admin',      N'admin123', N'Bùi Tá Lanh',   '0905100001', N'admin@sanbongmini.vn',      N'Admin',     N'Hoạt động'),
        (N'quanly01',   N'123456',   N'Ngô Võ Quý',    '0905100002', N'quanly01@sanbongmini.vn',   N'Quản lý',   N'Hoạt động'),
        (N'nhanvien01', N'123456',   N'Lê Văn Hùng',   '0905100003', N'nhanvien01@sanbongmini.vn', N'Nhân viên', N'Hoạt động'),
        (N'nhanvien02', N'123456',   N'Phạm Quốc Bảo', '0905100004', N'nhanvien02@sanbongmini.vn', N'Nhân viên', N'Hoạt động');
END
ELSE
BEGIN
    -- Nâng cấp tài khoản 'admin' lên đúng vai trò 'Admin' nếu đang dùng bản dữ liệu cũ
    UPDATE dbo.TaiKhoan SET VaiTro = N'Admin' WHERE TenDangNhap = N'admin' AND VaiTro <> N'Admin';
END
GO

-- 5.2. Dữ liệu bảng SanBong (8 sân bóng mini: 5 sân 5 người, 3 sân 7 người)
IF NOT EXISTS (SELECT 1 FROM dbo.SanBong)
BEGIN
    INSERT INTO dbo.SanBong (TenSan, LoaiSan, DonGiaTheoGio, TrangThai, GhiChu)
    VALUES
        (N'Sân 5A', N'Sân 5 người', 220000, N'Sẵn sàng',     N'Cỏ nhân tạo tiêu chuẩn, gần cổng chính'),
        (N'Sân 5B', N'Sân 5 người', 240000, N'Sẵn sàng',     N'Có mái che lưới chống nắng, đèn LED mới'),
        (N'Sân 5C', N'Sân 5 người', 250000, N'Đang sử dụng', N'Sân trung tâm, mặt cỏ êm'),
        (N'Sân 5D', N'Sân 5 người', 260000, N'Sẵn sàng',     N'Sân góc thoáng mát, có ghế chờ đội bóng'),
        (N'Sân 5E', N'Sân 5 người', 280000, N'Bảo trì',      N'Đang thay cỏ và bảo dưỡng hệ thống đèn'),
        (N'Sân 7A', N'Sân 7 người', 420000, N'Sẵn sàng',     N'Sân 7 tiêu chuẩn thi đấu phong trào'),
        (N'Sân 7B', N'Sân 7 người', 450000, N'Sẵn sàng',     N'Sân 7 chất lượng cao, có khán đài nhỏ'),
        (N'Sân 7C', N'Sân 7 người', 500000, N'Sẵn sàng',     N'Sân 7 VIP, hệ thống chiếu sáng chuẩn giải');
END
GO

-- 5.3. Dữ liệu bảng KhachHang (16 khách hàng)
IF NOT EXISTS (SELECT 1 FROM dbo.KhachHang)
BEGIN
    INSERT INTO dbo.KhachHang (HoTen, SoDienThoai, Email, DiaChi, NgayTao)
    VALUES
        (N'Nguyễn Văn Nam',      '0914111001', N'nam.nv@example.com',    N'48 Cao Thắng, Hải Châu, Đà Nẵng',       '2026-09-01 08:30:00'),
        (N'Trần Hoàng Phúc',     '0914111002', N'phuc.th@example.com',   N'120 Ông Ích Khiêm, Hải Châu, Đà Nẵng',  '2026-09-05 09:15:00'),
        (N'Lê Minh Tuấn',        '0914111003', N'tuan.lm@example.com',   N'55 Nguyễn Văn Linh, Hải Châu, Đà Nẵng', '2026-09-10 14:20:00'),
        (N'Phạm Đức Anh',        '0914111004', N'anh.pd@example.com',    N'19 Điện Biên Phủ, Thanh Khê, Đà Nẵng',  '2026-09-14 16:00:00'),
        (N'Huỳnh Tấn Phát',      '0914111005', N'phat.ht@example.com',   N'82 Tôn Đức Thắng, Liên Chiểu, Đà Nẵng', '2026-09-18 10:10:00'),
        (N'Võ Thành Đạt',        '0914111006', N'dat.vt@example.com',    N'34 Ngô Quyền, Sơn Trà, Đà Nẵng',        '2026-09-22 11:45:00'),
        (N'Đặng Quang Huy',      '0914111007', N'huy.dq@example.com',    N'210 Lê Duẩn, Hải Châu, Đà Nẵng',        '2026-10-01 15:30:00'),
        (N'Bùi Xuân Trường',     '0914111008', N'truong.bx@example.com', N'15 Núi Thành, Hải Châu, Đà Nẵng',       '2026-10-04 17:00:00'),
        (N'Đỗ Gia Khánh',        '0914111009', N'khanh.dg@example.com',  N'67 Phan Đăng Lưu, Hải Châu, Đà Nẵng',   '2026-10-08 08:40:00'),
        (N'Ngô Đình Khoa',       '0914111010', N'khoa.nd@example.com',   N'99 Cách Mạng Tháng 8, Cẩm Lệ, Đà Nẵng', '2026-10-12 13:25:00'),
        (N'Hồ Văn Cường',        '0914111011', N'cuong.hv@example.com',  N'142 Hùng Vương, Hải Châu, Đà Nẵng',     '2026-10-18 18:10:00'),
        (N'Trương Công Danh',    '0914111012', N'danh.tc@example.com',   N'77 Hoàng Diệu, Hải Châu, Đà Nẵng',      '2026-10-25 19:00:00'),
        (N'Nguyễn Hữu Nghĩa',    '0914111013', N'nghia.nh@example.com',  N'310 Trường Chinh, Cẩm Lệ, Đà Nẵng',     '2026-11-02 09:05:00'),
        (N'Phan Nhật Hoàng',     '0914111014', N'hoang.pn@example.com',  N'28 Võ Văn Kiệt, Sơn Trà, Đà Nẵng',      '2026-11-05 14:50:00'),
        (N'Lý Quốc Việt',        '0914111015', N'viet.lq@example.com',   N'105 Nguyễn Lương Bằng, Liên Chiểu',     '2026-11-09 16:30:00'),
        (N'Cao Văn Hải',         '0914111016', N'hai.cv@example.com',    N'14 Trần Phú, Hải Châu, Đà Nẵng',        '2026-11-12 10:00:00');
END
GO

-- 5.4. Dữ liệu bảng DichVu (10 dịch vụ sân bóng)
IF NOT EXISTS (SELECT 1 FROM dbo.DichVu)
BEGIN
    INSERT INTO dbo.DichVu (TenDichVu, DonViTinh, DonGia, SoLuongTon, TrangThai)
    VALUES
        (N'Nước suối Aquafina 500ml',         N'Chai',  10000,  120, N'Đang kinh doanh'),
        (N'Nước tăng lực Revive',             N'Chai',  15000,   95, N'Đang kinh doanh'),
        (N'Nước ngọt Sting dâu',              N'Chai',  15000,   80, N'Đang kinh doanh'),
        (N'Trà xanh 0 độ',                    N'Chai',  15000,   75, N'Đang kinh doanh'),
        (N'Thuê áo bíp thi đấu (bộ 7 áo)',    N'Bộ',    30000,   20, N'Đang kinh doanh'),
        (N'Thuê bóng thi đấu số 5',           N'Quả',   40000,   15, N'Đang kinh doanh'),
        (N'Thuê giày đá bóng sân cỏ nhân tạo',N'Đôi',   50000,   25, N'Đang kinh doanh'),
        (N'Thuê trọng tài điều khiển trận',   N'Trận',  150000,  10, N'Đang kinh doanh'),
        (N'Khăn lạnh',                        N'Cái',   5000,   200, N'Đang kinh doanh'),
        (N'Đá lạnh nguyên thùng',             N'Thùng', 20000,   30, N'Đang kinh doanh');
END
GO

-- 5.5. Dữ liệu bảng PhieuDatSan (15 phiếu: 10 Hoàn thành, 1 Đang đá, 3 Đã đặt, 1 Đã hủy)
IF NOT EXISTS (SELECT 1 FROM dbo.PhieuDatSan)
BEGIN
    INSERT INTO dbo.PhieuDatSan (
        MaKhachHang, MaSan, MaTaiKhoan,
        ThoiGianBatDau, ThoiGianKetThuc, NgayDat,
        DonGiaApDung, TienSan, TrangThai, GhiChu
    )
    VALUES
        (1,  1, 3, '2026-11-20 17:00:00', '2026-11-20 18:30:00', '2026-11-19 09:00:00', 220000, 330000,  N'Hoàn thành', N'Đội FC Cao Thắng đá giao hữu'),
        (2,  6, 3, '2026-11-22 18:00:00', '2026-11-22 19:30:00', '2026-11-21 10:30:00', 420000, 630000,  N'Hoàn thành', N'Trận giao lưu doanh nghiệp'),
        (3,  2, 4, '2026-11-25 19:00:00', '2026-11-25 20:00:00', '2026-11-24 14:00:00', 240000, 240000,  N'Hoàn thành', N'Đặt cố định tối thứ Tư'),
        (4,  7, 3, '2026-11-28 16:30:00', '2026-11-28 18:00:00', '2026-11-27 11:15:00', 450000, 675000,  N'Hoàn thành', N'Giải phong trào cuối tuần'),
        (5,  4, 4, '2026-12-01 17:30:00', '2026-12-01 19:00:00', '2026-11-30 16:45:00', 260000, 390000,  N'Hoàn thành', N'Khách quen đặt qua điện thoại'),
        (6,  8, 2, '2026-12-03 18:30:00', '2026-12-03 20:30:00', '2026-12-02 08:20:00', 500000, 1000000, N'Hoàn thành', N'Trận chung kết giải công ty'),
        (7,  1, 3, '2026-12-05 07:00:00', '2026-12-05 08:30:00', '2026-12-04 19:00:00', 220000, 330000,  N'Hoàn thành', N'Đá thể dục sáng thứ Bảy'),
        (8,  2, 4, '2026-12-07 17:00:00', '2026-12-07 18:30:00', '2026-12-06 15:10:00', 240000, 360000,  N'Hoàn thành', N'Đội sinh viên SPKT'),
        (9,  6, 3, '2026-12-09 19:00:00', '2026-12-09 20:30:00', '2026-12-08 12:00:00', 420000, 630000,  N'Hoàn thành', N'Đặt sân 7 buổi tối'),
        (10, 7, 4, '2026-12-11 18:00:00', '2026-12-11 19:30:00', '2026-12-10 09:40:00', 450000, 675000,  N'Hoàn thành', N'Đội FC Cẩm Lệ'),
        (11, 3, 3, '2026-12-13 17:00:00', '2026-12-13 18:30:00', '2026-12-12 14:00:00', 250000, 375000,  N'Đang đá',    N'Đang thi đấu, thanh toán sau trận'),
        (12, 1, 3, '2026-12-14 17:30:00', '2026-12-14 19:00:00', '2026-12-12 16:00:00', 220000, 330000,  N'Đã đặt',     N'Đặt trước cho tối mai'),
        (13, 6, 4, '2026-12-14 18:00:00', '2026-12-14 19:30:00', '2026-12-12 17:30:00', 420000, 630000,  N'Đã đặt',     N'Yêu cầu chuẩn bị sẵn bóng số 5'),
        (14, 8, 2, '2026-12-15 19:00:00', '2026-12-15 20:30:00', '2026-12-12 18:00:00', 500000, 750000,  N'Đã đặt',     N'Đội FC Sơn Trà'),
        (15, 1, 4, '2026-12-14 17:30:00', '2026-12-14 19:00:00', '2026-12-11 10:00:00', 220000, 330000,  N'Đã hủy',     N'Khách báo hủy sớm do bận việc');
END
GO

-- 5.6. Dữ liệu bảng ChiTietDichVu (23 dòng chi tiết dịch vụ khớp chính xác với hóa đơn)
IF NOT EXISTS (SELECT 1 FROM dbo.ChiTietDichVu)
BEGIN
    INSERT INTO dbo.ChiTietDichVu (MaDatSan, MaDichVu, SoLuong, DonGiaApDung, ThanhTien)
    VALUES
        (1,  1, 10, 10000,  100000),
        (1,  5,  1, 30000,   30000),
        (2,  2, 14, 15000,  210000),
        (2,  8,  1, 150000, 150000),
        (3,  3,  8, 15000,  120000),
        (3,  6,  1, 40000,   40000),
        (4,  1, 12, 10000,  120000),
        (4, 10,  1, 20000,   20000),
        (5,  2, 10, 15000,  150000),
        (5,  9, 10,  5000,   50000),
        (6,  2, 15, 15000,  225000),
        (6,  5,  2, 30000,   60000),
        (6,  8,  1, 150000, 150000),
        (7,  4, 10, 15000,  150000),
        (7,  6,  1, 40000,   40000),
        (8,  1, 10, 10000,  100000),
        (8,  7,  2, 50000,  100000),
        (9,  3, 12, 15000,  180000),
        (9, 10,  1, 20000,   20000),
        (10, 2, 12, 15000,  180000),
        (10, 5,  1, 30000,   30000),
        (11, 1,  8, 10000,   80000),
        (11, 6,  1, 40000,   40000);
END
GO

-- 5.7. Dữ liệu bảng HoaDon (10 hóa đơn thanh toán cho 10 phiếu Hoàn thành)
IF NOT EXISTS (SELECT 1 FROM dbo.HoaDon)
BEGIN
    INSERT INTO dbo.HoaDon (
        MaDatSan, MaTaiKhoan, NgayLap,
        TienSan, TienDichVu, GiamGia, TongTien,
        PhuongThucThanhToan, TrangThaiThanhToan
    )
    VALUES
        (1,  3, '2026-11-20 18:35:00', 330000,  130000, 0,     460000,  N'Tiền mặt',     N'Đã thanh toán'),
        (2,  3, '2026-11-22 19:35:00', 630000,  360000, 40000, 950000,  N'Chuyển khoản', N'Đã thanh toán'),
        (3,  4, '2026-11-25 20:05:00', 240000,  160000, 0,     400000,  N'Tiền mặt',     N'Đã thanh toán'),
        (4,  3, '2026-11-28 18:10:00', 675000,  140000, 15000, 800000,  N'Ví điện tử',   N'Đã thanh toán'),
        (5,  4, '2026-12-01 19:05:00', 390000,  200000, 0,     590000,  N'Chuyển khoản', N'Đã thanh toán'),
        (6,  2, '2026-12-03 20:35:00', 1000000, 435000, 35000, 1400000, N'Chuyển khoản', N'Đã thanh toán'),
        (7,  3, '2026-12-05 08:35:00', 330000,  190000, 20000, 500000,  N'Tiền mặt',     N'Đã thanh toán'),
        (8,  4, '2026-12-07 18:35:00', 360000,  200000, 0,     560000,  N'Ví điện tử',   N'Đã thanh toán'),
        (9,  3, '2026-12-09 20:35:00', 630000,  200000, 30000, 800000,  N'Chuyển khoản', N'Đã thanh toán'),
        (10, 4, '2026-12-11 19:35:00', 675000,  210000, 25000, 860000,  N'Tiền mặt',     N'Đã thanh toán');
END
GO

PRINT N'Khởi tạo và kiểm tra cơ sở dữ liệu QuanLySanBong thành công!';
GO
