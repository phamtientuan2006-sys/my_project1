using System.ComponentModel.DataAnnotations;   // các thuộc tính kiểm tra dữ liệu như [Required]
using Microsoft.AspNetCore.Http;   // IFormFile
namespace EventHub.Models
{
    // Dữ liệu của form Tạo/Sửa sự kiện.
    // IValidatableObject cho phép ta tự viết thêm quy tắc kiểm tra (ở hàm Validate bên dưới).
    public class SuKienFormViewModel : IValidatableObject
    {
        
        public int MaSuKien { get; set; }   // 0 khi tạo mới; có giá trị khi sửa

        [Required(ErrorMessage = "Vui lòng nhập tiêu đề")]
        [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]   // khớp độ rộng cột trong CSDL
        [Display(Name = "Tiêu đề")]
        public string TieuDe { get; set; } = "";

        [Display(Name = "Mô tả")]
        public string? MoTa { get; set; }   // dấu ? nghĩa là được để trống

        [Required(ErrorMessage = "Vui lòng nhập địa điểm")]
        [StringLength(300, ErrorMessage = "Địa điểm tối đa 300 ký tự")]
        [Display(Name = "Địa điểm")]
        public string DiaDiem { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng chọn chủ đề")]
        [Display(Name = "Chủ đề")]
        public int MaChuDe { get; set; }

        // DisplayFormat đặt định dạng yyyy-MM-ddTHH:mm để ô nhập ngày giờ của trình duyệt hiểu được.
        [Required(ErrorMessage = "Vui lòng chọn giờ bắt đầu")]
        [Display(Name = "Bắt đầu")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
        public DateTime ThoiGianBatDau { get; set; } = DateTime.Today.AddDays(14).AddHours(8);

        [Required(ErrorMessage = "Vui lòng chọn giờ kết thúc")]
        [Display(Name = "Kết thúc")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
        public DateTime ThoiGianKetThuc { get; set; } = DateTime.Today.AddDays(14).AddHours(12);

        [Range(1, 100000, ErrorMessage = "Sức chứa phải từ 1 trở lên")]   // CSDL cũng yêu cầu SucChua > 0
        [Display(Name = "Sức chứa")]
        public int SucChua { get; set; } = 50;
        [Display(Name = "Hạn đăng ký")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
        public DateTime? HanDangKy { get; set; }

        [Display(Name = "Mở check-in từ")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
        public DateTime? ThoiGianMoCheckIn { get; set; }

        [Display(Name = "Đóng check-in lúc")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
        public DateTime? ThoiGianDongCheckIn { get; set; }
        [Display(Name = "Ảnh bìa")]
        public IFormFile? AnhBiaFile { get; set; }

        public string? AnhBiaHienTai { get; set; }

        [Display(Name = "Xóa ảnh hiện tại")]
        public bool XoaAnh { get; set; }

        // Quy tắc riêng: giờ kết thúc phải sau giờ bắt đầu (CSDL cũng chặn điều này).
        public IEnumerable<ValidationResult> Validate(ValidationContext context)
        {
            if (ThoiGianKetThuc <= ThoiGianBatDau)
                yield return new ValidationResult(
                    "Giờ kết thúc phải sau giờ bắt đầu",
                    new[] { nameof(ThoiGianKetThuc) });   // lỗi sẽ hiện ngay dưới ô "Kết thúc"
                                                          // Hạn đăng ký không được sau giờ bắt đầu.
            if (HanDangKy.HasValue && HanDangKy.Value > ThoiGianBatDau)
                yield return new ValidationResult("Hạn đăng ký không được muộn hơn giờ bắt đầu",
                    new[] { nameof(HanDangKy) });

            // Giờ đóng check-in phải sau giờ mở.
            if (ThoiGianMoCheckIn.HasValue && ThoiGianDongCheckIn.HasValue
                && ThoiGianDongCheckIn.Value <= ThoiGianMoCheckIn.Value)
                yield return new ValidationResult("Giờ đóng check-in phải sau giờ mở check-in",
                    new[] { nameof(ThoiGianDongCheckIn) });
        }
    }

    // Một dòng trong bảng danh sách sự kiện.
    public class SuKienDongViewModel
    {
        public string TenNguoiToChuc { get; set; } = "";
        public int MaSuKien { get; set; }
        public string TieuDe { get; set; } = "";
        public string TenChuDe { get; set; } = "";
        public DateTime ThoiGianBatDau { get; set; }
        public int SucChua { get; set; }
        public string TrangThai { get; set; } = "";
        public string TrangThaiDuyet { get; set; } = "";
        public int SoDangKy { get; set; }    // số người đang đăng ký
        public int SoCheckIn { get; set; }   // số người đã check-in
        
    }
    public class DanhSachSuKienQuanLyViewModel
    {
        public List<SuKienDongViewModel> Dong { get; set; } = new();
        public List<ChuDe> DsChuDe { get; set; } = new();
        public string? TuKhoa { get; set; }
        public string? TrangThai { get; set; }
        public int? MaChuDe { get; set; }
        public int Trang { get; set; }
        public int TongTrang { get; set; }
        public int TongSoDong { get; set; }
        public bool LaQuanTri { get; set; }
    }
}