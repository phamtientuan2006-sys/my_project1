using System.ComponentModel.DataAnnotations;

namespace EventHub.Models
{
    public class ChuDeFormViewModel
    {
        public int MaChuDe { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên chủ đề")]
        [StringLength(100, ErrorMessage = "Tên chủ đề tối đa 100 ký tự")]
        [Display(Name = "Tên chủ đề")]
        public string TenChuDe { get; set; } = "";

        [StringLength(300, ErrorMessage = "Mô tả tối đa 300 ký tự")]
        [Display(Name = "Mô tả")]
        public string? MoTa { get; set; }
    }

    public class ChuDeDongViewModel
    {
        public int MaChuDe { get; set; }
        public string TenChuDe { get; set; } = "";
        public string? MoTa { get; set; }
        public int SoSuKien { get; set; }
    }
}

