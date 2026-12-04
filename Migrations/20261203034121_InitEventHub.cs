using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventHub.Migrations
{
    /// <inheritdoc />
    public partial class InitEventHub : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChuDe",
                columns: table => new
                {
                    MaChuDe = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenChuDe = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChuDe", x => x.MaChuDe);
                });

            migrationBuilder.CreateTable(
                name: "DienGia",
                columns: table => new
                {
                    MaDienGia = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HoTen = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DonVi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TieuSu = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AnhDaiDien = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DienGia", x => x.MaDienGia);
                });

            migrationBuilder.CreateTable(
                name: "VaiTro",
                columns: table => new
                {
                    MaVaiTro = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenVaiTro = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VaiTro", x => x.MaVaiTro);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung",
                columns: table => new
                {
                    MaNguoiDung = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MaVaiTro = table.Column<int>(type: "int", nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AnhDaiDien = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BiKhoa = table.Column<bool>(type: "bit", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_NguoiDung_NgayTao")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung", x => x.MaNguoiDung);
                    table.ForeignKey(
                        name: "FK_NguoiDung_VaiTro",
                        column: x => x.MaVaiTro,
                        principalTable: "VaiTro",
                        principalColumn: "MaVaiTro");
                });

            migrationBuilder.CreateTable(
                name: "SuKien",
                columns: table => new
                {
                    MaSuKien = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNguoiToChuc = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MaChuDe = table.Column<int>(type: "int", nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DiaDiem = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    AnhBia = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ThoiGianBatDau = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ThoiGianKetThuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SucChua = table.Column<int>(type: "int", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Nhap")
                        .Annotation("Relational:DefaultConstraintName", "DF_SuKien_TrangThai"),
                    TrangThaiDuyet = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "ChoDuyet")
                        .Annotation("Relational:DefaultConstraintName", "DF_SuKien_TrangThaiDuyet"),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_SuKien_NgayTao"),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_SuKien_NgayCapNhat"),
                    HanDangKy = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ThoiGianMoCheckIn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ThoiGianDongCheckIn = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SuKien", x => x.MaSuKien);
                    table.ForeignKey(
                        name: "FK_SuKien_ChuDe",
                        column: x => x.MaChuDe,
                        principalTable: "ChuDe",
                        principalColumn: "MaChuDe");
                    table.ForeignKey(
                        name: "FK_SuKien_NguoiToChuc",
                        column: x => x.MaNguoiToChuc,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung");
                });

            migrationBuilder.CreateTable(
                name: "DangKy",
                columns: table => new
                {
                    MaDangKy = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNguoiDung = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MaSuKien = table.Column<int>(type: "int", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "DaDangKy")
                        .Annotation("Relational:DefaultConstraintName", "DF_DangKy_TrangThai"),
                    NgayDangKy = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_DangKy_NgayDangKy"),
                    NgayHuy = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DangKy", x => x.MaDangKy);
                    table.ForeignKey(
                        name: "FK_DangKy_NguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung");
                    table.ForeignKey(
                        name: "FK_DangKy_SuKien",
                        column: x => x.MaSuKien,
                        principalTable: "SuKien",
                        principalColumn: "MaSuKien");
                });

            migrationBuilder.CreateTable(
                name: "PhanCongCheckIn",
                columns: table => new
                {
                    MaPhanCong = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaSuKien = table.Column<int>(type: "int", nullable: false),
                    MaNhanVien = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    NgayPhanCong = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_PhanCong_Ngay")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhanCongCheckIn", x => x.MaPhanCong);
                    table.ForeignKey(
                        name: "FK_PhanCong_NhanVien",
                        column: x => x.MaNhanVien,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung");
                    table.ForeignKey(
                        name: "FK_PhanCong_SuKien",
                        column: x => x.MaSuKien,
                        principalTable: "SuKien",
                        principalColumn: "MaSuKien");
                });

            migrationBuilder.CreateTable(
                name: "PhienHoiThao",
                columns: table => new
                {
                    MaPhien = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaSuKien = table.Column<int>(type: "int", nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhongHop = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ThoiGianBatDau = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ThoiGianKetThuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhienHoiThao", x => x.MaPhien);
                    table.ForeignKey(
                        name: "FK_PhienHoiThao_SuKien",
                        column: x => x.MaSuKien,
                        principalTable: "SuKien",
                        principalColumn: "MaSuKien",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Ve",
                columns: table => new
                {
                    MaVe = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaDangKy = table.Column<int>(type: "int", nullable: false),
                    SoVe = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "HopLe")
                        .Annotation("Relational:DefaultConstraintName", "DF_Ve_TrangThai"),
                    NgayPhatHanh = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_Ve_NgayPhatHanh"),
                    NgayGuiEmail = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PhienBan = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ve", x => x.MaVe);
                    table.ForeignKey(
                        name: "FK_Ve_DangKy",
                        column: x => x.MaDangKy,
                        principalTable: "DangKy",
                        principalColumn: "MaDangKy");
                });

            migrationBuilder.CreateTable(
                name: "PhienDienGia",
                columns: table => new
                {
                    MaPhien = table.Column<int>(type: "int", nullable: false),
                    MaDienGia = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhienDienGia", x => new { x.MaPhien, x.MaDienGia });
                    table.ForeignKey(
                        name: "FK_PhienDienGia_DienGia",
                        column: x => x.MaDienGia,
                        principalTable: "DienGia",
                        principalColumn: "MaDienGia",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PhienDienGia_Phien",
                        column: x => x.MaPhien,
                        principalTable: "PhienHoiThao",
                        principalColumn: "MaPhien",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CheckIn",
                columns: table => new
                {
                    MaCheckIn = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaVe = table.Column<int>(type: "int", nullable: false),
                    MaPhanCong = table.Column<int>(type: "int", nullable: false),
                    ThoiGianCheckIn = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_CheckIn_ThoiGian"),
                    HinhThuc = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "QR")
                        .Annotation("Relational:DefaultConstraintName", "DF_CheckIn_HinhThuc"),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckIn", x => x.MaCheckIn);
                    table.ForeignKey(
                        name: "FK_CheckIn_PhanCong",
                        column: x => x.MaPhanCong,
                        principalTable: "PhanCongCheckIn",
                        principalColumn: "MaPhanCong");
                    table.ForeignKey(
                        name: "FK_CheckIn_Ve",
                        column: x => x.MaVe,
                        principalTable: "Ve",
                        principalColumn: "MaVe");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CheckIn_MaPhanCong",
                table: "CheckIn",
                column: "MaPhanCong");

            migrationBuilder.CreateIndex(
                name: "IX_CheckIn_ThoiGian",
                table: "CheckIn",
                column: "ThoiGianCheckIn");

            migrationBuilder.CreateIndex(
                name: "UQ_CheckIn_MaVe",
                table: "CheckIn",
                column: "MaVe",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_ChuDe_TenChuDe",
                table: "ChuDe",
                column: "TenChuDe",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DangKy_SuKien",
                table: "DangKy",
                columns: new[] { "MaSuKien", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "UQ_DangKy_NguoiDung_SuKien",
                table: "DangKy",
                columns: new[] { "MaNguoiDung", "MaSuKien" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_MaVaiTro",
                table: "NguoiDung",
                column: "MaVaiTro");

            migrationBuilder.CreateIndex(
                name: "UQ_NguoiDung_Email",
                table: "NguoiDung",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhanCongCheckIn_MaNhanVien",
                table: "PhanCongCheckIn",
                column: "MaNhanVien");

            migrationBuilder.CreateIndex(
                name: "UQ_PhanCong_SuKien_NhanVien",
                table: "PhanCongCheckIn",
                columns: new[] { "MaSuKien", "MaNhanVien" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhienDienGia_MaDienGia",
                table: "PhienDienGia",
                column: "MaDienGia");

            migrationBuilder.CreateIndex(
                name: "IX_PhienHoiThao_SuKien",
                table: "PhienHoiThao",
                column: "MaSuKien");

            migrationBuilder.CreateIndex(
                name: "IX_SuKien_ChuDe",
                table: "SuKien",
                column: "MaChuDe");

            migrationBuilder.CreateIndex(
                name: "IX_SuKien_NguoiToChuc",
                table: "SuKien",
                column: "MaNguoiToChuc");

            migrationBuilder.CreateIndex(
                name: "IX_SuKien_ThoiGianBatDau",
                table: "SuKien",
                column: "ThoiGianBatDau");

            migrationBuilder.CreateIndex(
                name: "UQ_VaiTro_TenVaiTro",
                table: "VaiTro",
                column: "TenVaiTro",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Ve_MaDangKy",
                table: "Ve",
                column: "MaDangKy",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Ve_SoVe",
                table: "Ve",
                column: "SoVe",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CheckIn");

            migrationBuilder.DropTable(
                name: "PhienDienGia");

            migrationBuilder.DropTable(
                name: "PhanCongCheckIn");

            migrationBuilder.DropTable(
                name: "Ve");

            migrationBuilder.DropTable(
                name: "DienGia");

            migrationBuilder.DropTable(
                name: "PhienHoiThao");

            migrationBuilder.DropTable(
                name: "DangKy");

            migrationBuilder.DropTable(
                name: "SuKien");

            migrationBuilder.DropTable(
                name: "ChuDe");

            migrationBuilder.DropTable(
                name: "NguoiDung");

            migrationBuilder.DropTable(
                name: "VaiTro");
        }
    }
}
