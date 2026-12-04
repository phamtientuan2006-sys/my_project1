namespace EventHub.Models
{
    public class VeViewModel
    {
        public string TieuDe { get; set; } = "";        // tên sự kiện
        public string DiaDiem { get; set; } = "";       // địa điểm
        public DateTime ThoiGianBatDau { get; set; }    // giờ bắt đầu
        public string SoVe { get; set; } = "";          // mã vé (nội dung của QR)
        public string TrangThaiVe { get; set; } = "";   // HopLe / DaSuDung / DaHuy
        public string QrBase64 { get; set; } = "";      // ảnh QR đã mã hóa thành chuỗi chữ
        public int MaDangKy { get; set; }                  // mã đăng ký
        public int MaSuKien { get; set; }// mã sự kiện
        public string TrangThaiSuKien { get; set; } = "";   // để biết sự kiện có bị hủy không
    }
}