using System.ComponentModel.DataAnnotations;

namespace EventHub.Models
{
    // Dữ liệu của form Thêm/Sửa phiên hội thảo.
    public class PhienFormViewModel : IValidatableObject
    {
        public int MaPhien { get; set; }     // 0 khi thêm mới
        public int MaSuKien { get; set; }    // phiên này thuộc sự kiện nào

        [Required(ErrorMessage = "Vui lòng nhập tiêu đề phiên")]
        [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]
        [Display(Name = "Tiêu đề")]
        public string TieuDe { get; set; } = "";

        [Display(Name = "Mô tả")]
        public string? MoTa { get; set; }

        [StringLength(100, ErrorMessage = "Tên phòng tối đa 100 ký tự")]
        [Display(Name = "Phòng họp")]
        public string? PhongHop { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn giờ bắt đầu")]
        [Display(Name = "Bắt đầu")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
        public DateTime ThoiGianBatDau { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn giờ kết thúc")]
        [Display(Name = "Kết thúc")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
        public DateTime ThoiGianKetThuc { get; set; }

        // Danh sách mã diễn giả được tick chọn (các ô checkbox cùng tên "DienGiaIds" sẽ gom vào đây).
        public List<int> DienGiaIds { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext context)
        {
            if (ThoiGianKetThuc <= ThoiGianBatDau)
                yield return new ValidationResult("Giờ kết thúc phải sau giờ bắt đầu",
                    new[] { nameof(ThoiGianKetThuc) });
        }
    }

    // Dữ liệu của form Thêm diễn giả.
    public class DienGiaFormViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(200)]
        [Display(Name = "Họ và tên")]
        public string HoTen { get; set; } = "";

        [StringLength(200)]
        [Display(Name = "Đơn vị")]
        public string? DonVi { get; set; }

        [Display(Name = "Tiểu sử")]
        public string? TieuSu { get; set; }

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(256)]
        public string? Email { get; set; }
    }

    // Dữ liệu cho trang Chi tiết sự kiện.
    public class ChiTietSuKienViewModel
    {
        public SuKien SuKien { get; set; } = null!;
        public List<PhienHoiThao> Phiens { get; set; } = new();                   // các phiên (kèm diễn giả)
        public List<PhanCongCheckIn> PhanCongs { get; set; } = new();             // nhân viên đã được phân công
        public List<NguoiDung> NhanVienChuaPhanCong { get; set; } = new();        // nhân viên có thể gán thêm
    }
}