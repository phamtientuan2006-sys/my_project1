using System.ComponentModel.DataAnnotations;

namespace EventHub.Models
{
    public class TaiKhoanDongViewModel
    {
        public string MaNguoiDung { get; set; } = "";
        public string HoTen { get; set; } = "";
        public string Email { get; set; } = "";
        public string? SoDienThoai { get; set; }
        public string TenVaiTro { get; set; } = "";
        public bool BiKhoa { get; set; }
        public DateTime NgayTao { get; set; }
    }

    public class DanhSachTaiKhoanViewModel
    {
        public List<TaiKhoanDongViewModel> Dong { get; set; } = new();
        public string? TuKhoa { get; set; }
        public string? VaiTro { get; set; }
        public string? TrangThai { get; set; }
        public int Trang { get; set; }
        public int TongTrang { get; set; }
        public int TongSoDong { get; set; }
    }

    public class TaoTaiKhoanViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(200)]
        [Display(Name = "Họ và tên")]
        public string HoTen { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(256)]
        public string Email { get; set; } = "";

        [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự")]
        [Display(Name = "Số điện thoại")]
        public string? SoDienThoai { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn vai trò")]
        [Display(Name = "Vai trò")]
        public string VaiTro { get; set; } = "BanToChuc";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu từ 6 ký tự trở lên")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu tạm")]
        public string MatKhau { get; set; } = "";

        [DataType(DataType.Password)]
        [Compare(nameof(MatKhau), ErrorMessage = "Mật khẩu nhập lại không khớp")]
        [Display(Name = "Nhập lại mật khẩu")]
        public string NhapLaiMatKhau { get; set; } = "";
    }

    public class SuaTaiKhoanViewModel
    {
        public string MaNguoiDung { get; set; } = "";
        public string Email { get; set; } = "";   // chỉ để hiển thị, không cho sửa

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(200)]
        [Display(Name = "Họ và tên")]
        public string HoTen { get; set; } = "";

        [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự")]
        [Display(Name = "Số điện thoại")]
        public string? SoDienThoai { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn vai trò")]
        [Display(Name = "Vai trò")]
        public string VaiTro { get; set; } = "";
    }
}