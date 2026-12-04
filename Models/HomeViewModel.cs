namespace EventHub.Models
{
    public class HomeIndexViewModel
    {
        public List<SuKien> SuKienNoiBat { get; set; } = new();
        public List<ChuDe> ChuDes { get; set; } = new();
        public Dictionary<int, VwSoChoConLai> SoChoMap { get; set; } = new();
        public int TongSuKien { get; set; }
        public int TongDangKy { get; set; }
        public int TongDienGia { get; set; }
        public int TongChuDe { get; set; }
    }
}

