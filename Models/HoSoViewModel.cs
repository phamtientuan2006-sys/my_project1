using System.ComponentModel.DataAnnotations;

namespace EventHub.Models
{
    public class HoSoViewModel
    {
        public string Email { get; set; } = "";
        public string TenVaiTro { get; set; } = "";
        public string? AnhDaiDienHienTai { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(200)]
        [Display(Name = "Họ và tên")]
        public string HoTen { get; set; } = "";

        [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự")]
        [RegularExpression(@"^[0-9+\s().-]*$", ErrorMessage = "Số điện thoại chỉ gồm số và các ký tự + - ( ) .")]
        [Display(Name = "Số điện thoại")]
        public string? SoDienThoai { get; set; }

        [Display(Name = "Ảnh đại diện")]
        public IFormFile? AnhFile { get; set; }

        [Display(Name = "Xóa ảnh hiện tại")]
        public bool XoaAnh { get; set; }
    }
}