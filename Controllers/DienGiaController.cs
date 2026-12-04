using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers
{
    [Authorize(Roles = "BanToChuc,QuanTriVien")]
    public class DienGiaController : Controller
    {
        private readonly EventHubContext _db;
        public DienGiaController(EventHubContext context) { _db = context; }

        // Danh sách tất cả diễn giả.
        public async Task<IActionResult> Index()
        {
            var ds = await _db.DienGia.OrderBy(d => d.HoTen).ToListAsync();
            return View(ds);
        }

        public IActionResult Create() => View(new DienGiaFormViewModel());   // GET: form trống

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DienGiaFormViewModel m)      // POST
        {
            if (!ModelState.IsValid) return View(m);

            _db.DienGia.Add(new DienGium
            {
                HoTen = m.HoTen.Trim(),
                DonVi = m.DonVi,
                TieuSu = m.TieuSu,
                Email = m.Email
            });
            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = "Đã thêm diễn giả.";
            return RedirectToAction(nameof(Index));
        }
    }
}