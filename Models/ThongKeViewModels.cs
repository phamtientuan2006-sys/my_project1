namespace EventHub.Models
{
    // Một dòng "tên - số lượng" dùng chung cho nhiều bảng thống kê.
    public class DongDem
    {
        public string Ten { get; set; } = "";
        public int SoLuong { get; set; }
    }

    public class DongSuKienThongKe
    {
        public string TieuDe { get; set; } = "";
        public int SoDangKy { get; set; }
        public int SoCheckIn { get; set; }
    }

    // Thống kê của MỘT sự kiện.
    public class ThongKeSuKienViewModel
    {
        public SuKien SuKien { get; set; } = null!;
        public int TongDangKy { get; set; }
        public int DaCheckIn { get; set; }
        public int ChuaCheckIn { get; set; }
        public int DaHuy { get; set; }
        public int CheckInQr { get; set; }
        public int CheckInThuCong { get; set; }
        public double TyLeThamDu { get; set; }    // đã check-in / đăng ký (đơn vị %)
        public double TyLeLapDay { get; set; }    // đăng ký / sức chứa (đơn vị %)
        public List<string> NhanGio { get; set; } = new();          // nhãn trục ngang của biểu đồ
        public List<int> SoCheckInTheoGio { get; set; } = new();    // số check-in mỗi giờ
        public List<DongDem> TheoNhanVien { get; set; } = new();
    }

    // Thống kê toàn hệ thống (Admin).
    public class ThongKeTongQuanViewModel
    {
        public int TongSuKien { get; set; }
        public int TongNguoiDung { get; set; }
        public int TongDangKy { get; set; }
        public int TongCheckIn { get; set; }
        public double TyLeThamDu { get; set; }
        public List<DongDem> SuKienTheoTrangThai { get; set; } = new();
        public List<DongDem> NguoiDungTheoVaiTro { get; set; } = new();
        public List<DongSuKienThongKe> TopSuKien { get; set; } = new();
        public List<string> NhanNgay { get; set; } = new();
        public List<int> SoDangKyTheoNgay { get; set; } = new();
    }
}