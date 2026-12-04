namespace EventHub.Models
{
    public static class ThoiGianHelper
    {
        // Giờ trong CSDL là UTC, đổi sang giờ máy chủ để hiển thị.
        public static string Gio(DateTime? t) =>
            t == null ? "" : DateTime.SpecifyKind(t.Value, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM/yyyy HH:mm");

        public static string NhanDangKy(string? s) => s switch
        {
            "DaDangKy" => "Đã đăng ký",
            "DaHuy" => "Đã hủy",
            _ => s ?? ""
        };

        public static string NhanVe(string? s) => s switch
        {
            "HopLe" => "Hợp lệ",
            "DaSuDung" => "Đã sử dụng",
            "DaHuy" => "Đã hủy",
            _ => s ?? ""
        };

        public static string NhanHinhThuc(string? s) => s switch
        {
            "QR" => "Quét QR",
            "ThuCong" => "Thủ công",
            _ => s ?? ""
        };
        public static string NhanSuKien(string? s) => s switch
        {
            "Nhap" => "Nháp",
            "DangMo" => "Đang mở",
            "DangDienRa" => "Đang diễn ra",
            "KetThuc" => "Kết thúc",
            "DaHuy" => "Đã hủy",
            _ => s ?? ""
        };
    }

    public class NguoiThamDuDongViewModel
    {
        public int MaDangKy { get; set; }
        public string HoTen { get; set; } = "";
        public string Email { get; set; } = "";
        public string? SoDienThoai { get; set; }
        public DateTime NgayDangKy { get; set; }
        public string TrangThaiDangKy { get; set; } = "";
        public string? TrangThaiVe { get; set; }
        public DateTime? ThoiGianCheckIn { get; set; }
        public string? HinhThuc { get; set; }
    }

    public class DanhSachNguoiThamDuViewModel
    {
        public SuKien SuKien { get; set; } = null!;
        public List<NguoiThamDuDongViewModel> Dong { get; set; } = new();

        public string? TuKhoa { get; set; }
        public string? TrangThai { get; set; }
        public int Trang { get; set; }
        public int TongTrang { get; set; }
        public int TongSoDong { get; set; }

        public int TongDangKy { get; set; }
        public int DaCheckIn { get; set; }
        public int ChuaCheckIn { get; set; }
        public int DaHuy { get; set; }
    }
}