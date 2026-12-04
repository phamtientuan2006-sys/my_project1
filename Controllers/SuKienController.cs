using System.Security.Claims;           // để lấy Id người đang đăng nhập (kể cả khi chưa đăng nhập)
using EventHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers
{
    public class SuKienController : Controller
    {
        private readonly EventHubContext _db;
        public SuKienController(EventHubContext context)
        {
            _db = context;
        }

        // GET: SuKien  (trang công khai)
        public async Task<IActionResult> Index(int? maChuDe, string? tuKhoa)
        {
            var query = _db.SuKiens
                .Include(s => s.MaChuDeNavigation)
                .Include(s => s.MaNguoiToChucNavigation)
                // SỬA LỖI 1: chỉ hiện sự kiện đã công bố (không phải nháp) và không bị khóa.
                .Where(s => s.TrangThaiDuyet == "DaDuyet" && s.TrangThai != "Nhap");

            if (maChuDe.HasValue && maChuDe.Value > 0)
            {
                query = query.Where(s => s.MaChuDe == maChuDe.Value);
            }
            if (!string.IsNullOrEmpty(tuKhoa))
            {
                var keyword = tuKhoa.Trim();
                query = query.Where(s => s.TieuDe.Contains(keyword) || s.DiaDiem != null && s.DiaDiem.Contains(keyword));
            }

            // SỬA: đặt tên ChuDes (có chữ s) cho khớp với view, nên ô chọn chủ đề sẽ có dữ liệu.
            ViewBag.ChuDes = await _db.ChuDes.OrderBy(c => c.TenChuDe).ToListAsync();
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.MaChuDe = maChuDe;

            var danhsachSuKien = await query.OrderByDescending(s => s.ThoiGianBatDau).ToListAsync();
            var ids = danhsachSuKien.Select(s => s.MaSuKien).ToList();
            var counts = await _db.DangKies
                .Where(d => ids.Contains(d.MaSuKien) && d.TrangThai == "DaDangKy")
                .GroupBy(d => d.MaSuKien)
                .Select(g => new { MaSuKien = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.MaSuKien, x => x.Count);

            ViewBag.SoChoMap = danhsachSuKien.ToDictionary(
                s => s.MaSuKien,
                s =>
                {
                    var daDangKy = counts.GetValueOrDefault(s.MaSuKien, 0);
                    return new VwSoChoConLai
                    {
                        MaSuKien = s.MaSuKien,
                        TieuDe = s.TieuDe,
                        SucChua = s.SucChua,
                        SoDaDangKy = daDangKy,
                        SoChoConLai = Math.Max(0, s.SucChua - daDangKy)
                    };
                });

            return View(danhsachSuKien);
        }

        // GET: /SuKien/Details/5
        public async Task<IActionResult> Details(int id)
        {
            // Id người đang đăng nhập; là null nếu chưa đăng nhập.
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var laQuanTri = User.IsInRole("QuanTriVien");

            var suKien = await _db.SuKiens
                .Include(s => s.MaChuDeNavigation)
                .Include(s => s.MaNguoiToChucNavigation)
                .Include(s => s.PhienHoiThaos)
                    .ThenInclude(p => p.MaDienGia)
                // SỬA LỖI 1: ai cũng xem được sự kiện đã công bố;
                // sự kiện nháp/bị khóa chỉ chủ sự kiện hoặc quản trị viên xem được (người khác nhận 404).
                .FirstOrDefaultAsync(s => s.MaSuKien == id
                    && ((s.TrangThaiDuyet == "DaDuyet" && s.TrangThai != "Nhap")
                        || laQuanTri
                        || s.MaNguoiToChuc == userId));

            if (suKien == null)
            {
                return NotFound();
            }

            var soDaDangKy = await _db.DangKies
                .CountAsync(d => d.MaSuKien == id && d.TrangThai == "DaDangKy");
            var soCho = new VwSoChoConLai
            {
                MaSuKien = suKien.MaSuKien,
                TieuDe = suKien.TieuDe,
                SucChua = suKien.SucChua,
                SoDaDangKy = soDaDangKy,
                SoChoConLai = Math.Max(0, suKien.SucChua - soDaDangKy)
            };
            ViewBag.SoChoConLai = soCho;

            // Người này đã đăng ký sự kiện chưa? (để hiện "Xem vé" thay cho nút đăng ký: UC-M2 luồng A2)
            var daDangKy = userId != null && await _db.DangKies
                .AnyAsync(d => d.MaSuKien == id && d.MaNguoiDung == userId && d.TrangThai == "DaDangKy");
            ViewBag.DaDangKy = daDangKy;

            // Lý do không cho đăng ký (null nếu đăng ký được); dùng luật chung ở SuKien.MoRong.cs.
            var lyDo = suKien.KiemTraNhanDangKy(DateTime.Now);
            if (lyDo == null && (soCho?.SoChoConLai ?? 0) <= 0) lyDo = "Sự kiện đã hết chỗ.";
            ViewBag.LyDoDong = lyDo;

            return View(suKien);
        }
    }
}