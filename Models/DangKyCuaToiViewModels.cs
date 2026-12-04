namespace EventHub.Models
{
    public class DangKyCuaToiDongViewModel
    {
        public int MaDangKy { get; set; }
        public int MaSuKien { get; set; }
        public string TieuDe { get; set; } = "";
        public string? DiaDiem { get; set; }
        public DateTime ThoiGianBatDau { get; set; }
        public DateTime ThoiGianKetThuc { get; set; }
        public string TrangThaiSuKien { get; set; } = "";
        public string TrangThaiDangKy { get; set; } = "";
        public DateTime NgayDangKy { get; set; }
        public DateTime? NgayHuy { get; set; }
        public DateTime? ThoiGianCheckIn { get; set; }
        public string MaTrangThai { get; set; } = "";   // SapDienRa, ChuaCheckIn, DaThamDu, VangMat, DaHuy, SuKienHuy
    }

    public class DangKyCuaToiViewModel
    {
        public List<DangKyCuaToiDongViewModel> Dong { get; set; } = new();
        public string Loc { get; set; } = "";           // "", SapToi, DaThamDu, VangMat, Huy
        public int Trang { get; set; }
        public int TongTrang { get; set; }
        public int TongTatCa { get; set; }
        public int SoSapToi { get; set; }
        public int SoDaThamDu { get; set; }
        public int SoVangMat { get; set; }
        public int SoHuy { get; set; }
    }

    public static class TrangThaiThamDu
    {
        // Xác định trạng thái tham dự của một đăng ký tại thời điểm "bayGio".
        public static string Ma(DangKyCuaToiDongViewModel r, DateTime bayGio)
        {
            if (r.TrangThaiDangKy == "DaHuy") return "DaHuy";
            if (r.TrangThaiSuKien == "DaHuy") return "SuKienHuy";
            if (r.ThoiGianCheckIn != null) return "DaThamDu";
            if (r.ThoiGianKetThuc < bayGio) return "VangMat";
            if (r.ThoiGianBatDau <= bayGio) return "ChuaCheckIn";
            return "SapDienRa";
        }

        public static (string Nhan, string Mau) HienThi(string ma) => ma switch
        {
            "SapDienRa" => ("Sắp diễn ra", "primary"),
            "ChuaCheckIn" => ("Đang diễn ra - chưa check-in", "warning"),
            "DaThamDu" => ("Đã tham dự", "success"),
            "VangMat" => ("Vắng mặt", "dark"),
            "DaHuy" => ("Đã hủy đăng ký", "secondary"),
            "SuKienHuy" => ("Sự kiện bị hủy", "danger"),
            _ => (ma, "light")
        };
    }
}