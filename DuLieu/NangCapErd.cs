using Microsoft.EntityFrameworkCore;

namespace ThuCongMyNghe.DuLieu;

/// <summary>
/// Nâng cấp database đã có dữ liệu cho khớp ERD mà không mất dữ liệu.
/// EnsureCreated chỉ tạo database mới nên database cũ được sửa bằng các câu T-SQL dưới đây.
/// Mỗi bước tự kiểm tra trước khi làm, chạy lại nhiều lần không sao.
/// Mỗi bước là một batch riêng để câu sau thấy được cột/bảng câu trước vừa tạo.
/// </summary>
public static class NangCapErd
{
    public static readonly string[] Steps =
    [
        // ===== 1. Bảng mới theo ERD =====
        """
        IF OBJECT_ID(N'dbo.TINH_THANH', N'U') IS NULL
            CREATE TABLE dbo.TINH_THANH (
                MaTinh int IDENTITY(1,1) NOT NULL,
                TenTinh nvarchar(100) NOT NULL,
                LoaiDonViTinh nvarchar(30) NOT NULL,
                CONSTRAINT PK_TINH_THANH PRIMARY KEY (MaTinh)
            );
        """,
        """
        IF OBJECT_ID(N'dbo.PHUONG_XA', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.PHUONG_XA (
                MaPhuong int IDENTITY(1,1) NOT NULL,
                MaTinh int NOT NULL,
                TenPhuong nvarchar(100) NOT NULL,
                LoaiDonViPhuong nvarchar(30) NOT NULL,
                CONSTRAINT PK_PHUONG_XA PRIMARY KEY (MaPhuong),
                CONSTRAINT FK_PHUONG_XA_TINH_THANH_MaTinh FOREIGN KEY (MaTinh)
                    REFERENCES dbo.TINH_THANH (MaTinh)
            );
            CREATE INDEX IX_PHUONG_XA_MaTinh ON dbo.PHUONG_XA (MaTinh);
        END
        """,
        """
        IF OBJECT_ID(N'dbo.QUOC_GIA', N'U') IS NULL
            CREATE TABLE dbo.QUOC_GIA (
                MaQG int IDENTITY(1,1) NOT NULL,
                TenQG nvarchar(100) NOT NULL,
                MaISO nvarchar(10) NULL,
                CONSTRAINT PK_QUOC_GIA PRIMARY KEY (MaQG)
            );
        IF NOT EXISTS (SELECT 1 FROM dbo.QUOC_GIA WHERE MaISO = N'VN')
            INSERT INTO dbo.QUOC_GIA (TenQG, MaISO) VALUES (N'Việt Nam', N'VN');
        """,
        """
        IF OBJECT_ID(N'dbo.PHUONG_THUC_TT', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.PHUONG_THUC_TT (
                MaPT int IDENTITY(1,1) NOT NULL,
                TenPT nvarchar(50) NOT NULL,
                MoTaPT nvarchar(100) NULL,
                CONSTRAINT PK_PHUONG_THUC_TT PRIMARY KEY (MaPT)
            );
            SET IDENTITY_INSERT dbo.PHUONG_THUC_TT ON;
            INSERT INTO dbo.PHUONG_THUC_TT (MaPT, TenPT, MoTaPT) VALUES
                (1, N'Thanh toán khi nhận hàng (COD)', N'Trả tiền mặt cho nhân viên giao hàng'),
                (2, N'Chuyển khoản ngân hàng', N'Ngừng nhận ở đơn mới, chỉ còn ở đơn cũ');
            SET IDENTITY_INSERT dbo.PHUONG_THUC_TT OFF;
        END
        """,
        """
        IF OBJECT_ID(N'dbo.KHACH_HANG', N'U') IS NULL
            CREATE TABLE dbo.KHACH_HANG (
                MaND nvarchar(450) NOT NULL,
                NgaySinh date NULL,
                GioiTinh nvarchar(10) NULL,
                NgayDangKy datetime2 NOT NULL,
                CONSTRAINT PK_KHACH_HANG PRIMARY KEY (MaND),
                CONSTRAINT FK_KHACH_HANG_NGUOI_DUNG_MaND FOREIGN KEY (MaND)
                    REFERENCES dbo.NGUOI_DUNG (MaND) ON DELETE CASCADE
            );
        """,
        """
        IF OBJECT_ID(N'dbo.NHAN_VIEN', N'U') IS NULL
            CREATE TABLE dbo.NHAN_VIEN (
                MaND nvarchar(450) NOT NULL,
                ChucVu nvarchar(50) NOT NULL,
                NgayVaoLam date NOT NULL,
                TrangThaiLV nvarchar(20) NOT NULL,
                CONSTRAINT PK_NHAN_VIEN PRIMARY KEY (MaND),
                CONSTRAINT FK_NHAN_VIEN_NGUOI_DUNG_MaND FOREIGN KEY (MaND)
                    REFERENCES dbo.NGUOI_DUNG (MaND) ON DELETE CASCADE
            );
        """,
        // ===== 2. Cột mới trong bảng cũ =====
        """
        IF COL_LENGTH(N'dbo.NGUOI_DUNG', N'TrangThaiTK') IS NULL
        BEGIN
            ALTER TABLE dbo.NGUOI_DUNG ADD TrangThaiTK nvarchar(20) NOT NULL
                CONSTRAINT DF_NGUOI_DUNG_TrangThaiTK DEFAULT N'Hoạt động';
            -- Tài khoản bị quản trị khóa (khóa vô thời hạn) thì ghi Đã khóa.
            EXEC (N'UPDATE dbo.NGUOI_DUNG SET TrangThaiTK = N''Đã khóa'' WHERE KhoaDen > ''9000-01-01''');
        END
        """,
        """
        IF COL_LENGTH(N'dbo.VAI_TRO', N'MoTaVaiTro') IS NULL
            ALTER TABLE dbo.VAI_TRO ADD MoTaVaiTro nvarchar(100) NULL;
        IF COL_LENGTH(N'dbo.CHAT_LIEU', N'MoTaChatLieu') IS NULL
            ALTER TABLE dbo.CHAT_LIEU ADD MoTaChatLieu nvarchar(255) NULL;
        IF COL_LENGTH(N'dbo.MUC_DICH', N'MoTaMucDich') IS NULL
            ALTER TABLE dbo.MUC_DICH ADD MoTaMucDich nvarchar(255) NULL;
        IF COL_LENGTH(N'dbo.NHA_CUNG_CAP', N'GhiChuNCC') IS NULL
            ALTER TABLE dbo.NHA_CUNG_CAP ADD GhiChuNCC nvarchar(255) NULL;
        """,
        """
        IF COL_LENGTH(N'dbo.NHA_CUNG_CAP', N'MaQG') IS NULL
        BEGIN
            ALTER TABLE dbo.NHA_CUNG_CAP ADD MaQG int NULL;
            -- Nhà cung cấp cũ đều ở Việt Nam.
            EXEC (N'
                UPDATE dbo.NHA_CUNG_CAP SET MaQG = (SELECT TOP 1 MaQG FROM dbo.QUOC_GIA WHERE MaISO = N''VN'');
                ALTER TABLE dbo.NHA_CUNG_CAP ALTER COLUMN MaQG int NOT NULL;
                ALTER TABLE dbo.NHA_CUNG_CAP ADD CONSTRAINT FK_NHA_CUNG_CAP_QUOC_GIA_MaQG
                    FOREIGN KEY (MaQG) REFERENCES dbo.QUOC_GIA (MaQG);
                CREATE INDEX IX_NHA_CUNG_CAP_MaQG ON dbo.NHA_CUNG_CAP (MaQG);');
        END
        """,
        """
        IF COL_LENGTH(N'dbo.NHA_CUNG_CAP', N'MaPhuong') IS NULL
        BEGIN
            ALTER TABLE dbo.NHA_CUNG_CAP ADD MaPhuong int NULL
                CONSTRAINT FK_NHA_CUNG_CAP_PHUONG_XA_MaPhuong REFERENCES dbo.PHUONG_XA (MaPhuong);
            EXEC (N'CREATE INDEX IX_NHA_CUNG_CAP_MaPhuong ON dbo.NHA_CUNG_CAP (MaPhuong);');
        END
        """,
        """
        IF COL_LENGTH(N'dbo.GIAO_HANG', N'MaPhuong') IS NULL
        BEGIN
            ALTER TABLE dbo.GIAO_HANG ADD MaPhuong int NULL
                CONSTRAINT FK_GIAO_HANG_PHUONG_XA_MaPhuong REFERENCES dbo.PHUONG_XA (MaPhuong);
            EXEC (N'CREATE INDEX IX_GIAO_HANG_MaPhuong ON dbo.GIAO_HANG (MaPhuong);');
        END
        """,
        """
        IF COL_LENGTH(N'dbo.DON_HANG', N'MaNV') IS NULL
        BEGIN
            ALTER TABLE dbo.DON_HANG ADD MaNV nvarchar(450) NULL
                CONSTRAINT FK_DON_HANG_NHAN_VIEN_MaNV REFERENCES dbo.NHAN_VIEN (MaND);
            EXEC (N'CREATE INDEX IX_DON_HANG_MaNV ON dbo.DON_HANG (MaNV);');
        END
        """,
        // ===== 3. THANH_TOAN: cột chữ PhuongThucTT -> khóa ngoại MaPT tới PHUONG_THUC_TT =====
        """
        IF COL_LENGTH(N'dbo.THANH_TOAN', N'PhuongThucTT') IS NOT NULL
        BEGIN
            IF COL_LENGTH(N'dbo.THANH_TOAN', N'MaPT') IS NULL
                ALTER TABLE dbo.THANH_TOAN ADD MaPT int NULL;
            EXEC (N'
                UPDATE dbo.THANH_TOAN SET MaPT = CASE WHEN PhuongThucTT = N''BankTransfer'' THEN 2 ELSE 1 END;
                ALTER TABLE dbo.THANH_TOAN ALTER COLUMN MaPT int NOT NULL;
                ALTER TABLE dbo.THANH_TOAN DROP COLUMN PhuongThucTT;
                ALTER TABLE dbo.THANH_TOAN ADD CONSTRAINT FK_THANH_TOAN_PHUONG_THUC_TT_MaPT
                    FOREIGN KEY (MaPT) REFERENCES dbo.PHUONG_THUC_TT (MaPT);
                CREATE INDEX IX_THANH_TOAN_MaPT ON dbo.THANH_TOAN (MaPT);');
        END
        """,
        // ===== 4. KHACH_HANG / NHAN_VIEN cho người dùng đã có =====
        """
        INSERT INTO dbo.KHACH_HANG (MaND, NgayDangKy)
        SELECT u.MaND, u.NgayTaoTK FROM dbo.NGUOI_DUNG u
        WHERE NOT EXISTS (SELECT 1 FROM dbo.KHACH_HANG k WHERE k.MaND = u.MaND)
          AND (EXISTS (SELECT 1 FROM dbo.DON_HANG d WHERE d.MaND = u.MaND)
               OR EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG_VAI_TRO ur
                          JOIN dbo.VAI_TRO r ON r.MaVaiTro = ur.MaVaiTro
                          WHERE ur.MaND = u.MaND AND r.TenVaiTro = N'Customer'));
        INSERT INTO dbo.NHAN_VIEN (MaND, ChucVu, NgayVaoLam, TrangThaiLV)
        SELECT u.MaND,
               CASE WHEN EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG_VAI_TRO ur
                                 JOIN dbo.VAI_TRO r ON r.MaVaiTro = ur.MaVaiTro
                                 WHERE ur.MaND = u.MaND AND r.TenVaiTro = N'Admin')
                    THEN N'Quản trị viên' ELSE N'Nhân viên bán hàng' END,
               CAST(u.NgayTaoTK AS date), N'Đang làm việc'
        FROM dbo.NGUOI_DUNG u
        WHERE NOT EXISTS (SELECT 1 FROM dbo.NHAN_VIEN n WHERE n.MaND = u.MaND)
          AND EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG_VAI_TRO ur
                      JOIN dbo.VAI_TRO r ON r.MaVaiTro = ur.MaVaiTro
                      WHERE ur.MaND = u.MaND AND r.TenVaiTro IN (N'Admin', N'Employee'));
        """,
        // ===== 5. DON_HANG.MaND trỏ tới KHACH_HANG thay vì NGUOI_DUNG (quan hệ DAT) =====
        """
        DECLARE @fk sysname = (
            SELECT TOP 1 name FROM sys.foreign_keys
            WHERE parent_object_id = OBJECT_ID(N'dbo.DON_HANG')
              AND referenced_object_id = OBJECT_ID(N'dbo.NGUOI_DUNG'));
        IF @fk IS NOT NULL
        BEGIN
            EXEC (N'ALTER TABLE dbo.DON_HANG DROP CONSTRAINT ' + @fk);
            ALTER TABLE dbo.DON_HANG ADD CONSTRAINT FK_DON_HANG_KHACH_HANG_MaND
                FOREIGN KEY (MaND) REFERENCES dbo.KHACH_HANG (MaND);
        END
        """,
        // ===== 6. Bỏ phần không có trong ERD =====
        """
        DECLARE @ix sysname = (
            SELECT TOP 1 i.name FROM sys.indexes i
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.object_id = OBJECT_ID(N'dbo.DON_HANG') AND c.name = N'MaTraCuu');
        IF @ix IS NOT NULL
            EXEC (N'DROP INDEX ' + @ix + N' ON dbo.DON_HANG');
        IF COL_LENGTH(N'dbo.DON_HANG', N'MaTraCuu') IS NOT NULL
            ALTER TABLE dbo.DON_HANG DROP COLUMN MaTraCuu;
        IF OBJECT_ID(N'dbo.DANH_GIA', N'U') IS NOT NULL
            DROP TABLE dbo.DANH_GIA;
        IF COL_LENGTH(N'dbo.NGUOI_DUNG', N'DiaChi') IS NOT NULL
            ALTER TABLE dbo.NGUOI_DUNG DROP COLUMN DiaChi;
        """,
    ];

    public static async Task RunAsync(ApplicationDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var step in Steps)
            await db.Database.ExecuteSqlRawAsync(step);
        await transaction.CommitAsync();
    }
}
