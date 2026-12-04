namespace EventHub.Models
{
    public partial class SuKien   // "partial": bổ sung thêm cho class SuKien đã có sẵn
    {
        // 3 thuộc tính ứng với 3 cột vừa thêm. Dấu ? nghĩa là được để trống.
        public DateTime? HanDangKy { get; set; }
        public DateTime? ThoiGianMoCheckIn { get; set; }
        public DateTime? ThoiGianDongCheckIn { get; set; }

        // Kiểm tra sự kiện có đang nhận đăng ký không.
        // Trả về null nếu được; ngược lại trả về lý do bằng chữ.
        public string? KiemTraNhanDangKy(DateTime bayGio)
        {
            if (TrangThaiDuyet != "DaDuyet" || TrangThai != "DangMo")
                return "Sự kiện hiện chưa mở đăng ký.";

            // Hạn đăng ký để trống thì lấy giờ bắt đầu sự kiện làm hạn.
            if ((HanDangKy ?? ThoiGianBatDau) < bayGio)
                return "Đã hết hạn đăng ký.";

            return null;
        }

        // Kiểm tra sự kiện có cho check-in lúc này không (BR-06 và BR-09).
        public string? KiemTraCheckIn(DateTime bayGio)
        {
            if (TrangThai == "DaHuy") return "Sự kiện đã bị hủy.";
            if (TrangThaiDuyet != "DaDuyet") return "Sự kiện đang bị khóa.";
            if (TrangThai == "Nhap") return "Sự kiện chưa được công bố.";

            // Chưa cấu hình thì mặc định mở trước giờ bắt đầu 2 tiếng và đóng khi sự kiện kết thúc.
            var mo = ThoiGianMoCheckIn ?? ThoiGianBatDau.AddHours(-2);
            var dong = ThoiGianDongCheckIn ?? ThoiGianKetThuc;

            if (bayGio < mo) return $"Chưa đến giờ check-in (mở lúc {mo:HH:mm dd/MM/yyyy}).";
            if (bayGio > dong) return $"Đã hết thời gian check-in (đóng lúc {dong:HH:mm dd/MM/yyyy}).";
            return null;
        }
    }
}