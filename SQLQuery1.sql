IF NOT EXISTS (SELECT 1 FROM dbo.VaiTro)
BEGIN
    IF OBJECTPROPERTY(OBJECT_ID('dbo.VaiTro'), 'TableHasIdentity') = 1
        SET IDENTITY_INSERT dbo.VaiTro ON;

    INSERT INTO dbo.VaiTro (MaVaiTro, TenVaiTro)
    VALUES (1, N'QuanTriVien'), (2, N'BanToChuc'), (3, N'NguoiThamDu'), (4, N'NhanVienCheckIn');

    IF OBJECTPROPERTY(OBJECT_ID('dbo.VaiTro'), 'TableHasIdentity') = 1
        SET IDENTITY_INSERT dbo.VaiTro OFF;
END

SELECT * FROM dbo.VaiTro;