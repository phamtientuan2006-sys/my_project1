using EventHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace EventHub.Controllers
{
    public class HomeController : Controller
    {
        private readonly EventHubContext _db;

        public HomeController(EventHubContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var now = DateTime.Now;
            var published = _db.SuKiens
                .Include(s => s.MaChuDeNavigation)
                .Include(s => s.MaNguoiToChucNavigation)
                .Where(s => s.TrangThaiDuyet == "DaDuyet" && s.TrangThai != "Nhap" && s.TrangThai != "DaHuy");

            var suKiens = await published
                .OrderByDescending(s => s.ThoiGianBatDau >= now)
                .ThenBy(s => s.ThoiGianBatDau >= now ? s.ThoiGianBatDau : DateTime.MaxValue)
                .ThenByDescending(s => s.ThoiGianBatDau)
                .Take(6)
                .ToListAsync();

            var ids = suKiens.Select(s => s.MaSuKien).ToList();
            var counts = await _db.DangKies
                .Where(d => ids.Contains(d.MaSuKien) && d.TrangThai == "DaDangKy")
                .GroupBy(d => d.MaSuKien)
                .Select(g => new { MaSuKien = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.MaSuKien, x => x.Count);

            var soChoMap = suKiens.ToDictionary(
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

            var vm = new HomeIndexViewModel
            {
                SuKienNoiBat = suKiens,
                ChuDes = await _db.ChuDes.OrderBy(c => c.TenChuDe).ToListAsync(),
                SoChoMap = soChoMap,
                TongSuKien = await published.CountAsync(),
                TongDangKy = await _db.DangKies.CountAsync(d => d.TrangThai == "DaDangKy"),
                TongDienGia = await _db.DienGia.CountAsync(),
                TongChuDe = await _db.ChuDes.CountAsync()
            };

            return View(vm);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
