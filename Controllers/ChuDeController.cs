using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers
{
    [Authorize(Roles = "BanToChuc,QuanTriVien")]
    public class ChuDeController : Controller
    {
        private readonly EventHubContext _db;

        public ChuDeController(EventHubContext context)
        {
            _db = context;
        }

        public async Task<IActionResult> Index()
        {
            var ds = await _db.ChuDes
                .OrderBy(c => c.TenChuDe)
                .Select(c => new ChuDeDongViewModel
                {
                    MaChuDe = c.MaChuDe,
                    TenChuDe = c.TenChuDe,
                    MoTa = c.MoTa,
                    SoSuKien = c.SuKiens.Count()
                })
                .ToListAsync();

            return View(ds);
        }

        public IActionResult Create(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new ChuDeFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ChuDeFormViewModel m, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid) return View(m);

            var ten = m.TenChuDe.Trim();
            var trung = await _db.ChuDes.AnyAsync(c => c.TenChuDe.ToLower() == ten.ToLower());
            if (trung)
            {
                ModelState.AddModelError(nameof(m.TenChuDe), "Tên chủ đề này đã tồn tại.");
                return View(m);
            }

            _db.ChuDes.Add(new ChuDe
            {
                TenChuDe = ten,
                MoTa = string.IsNullOrWhiteSpace(m.MoTa) ? null : m.MoTa.Trim()
            });
            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = $"Đã thêm chủ đề \"{ten}\".";
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var cd = await _db.ChuDes.FindAsync(id);
            if (cd == null) return NotFound();

            return View(new ChuDeFormViewModel
            {
                MaChuDe = cd.MaChuDe,
                TenChuDe = cd.TenChuDe,
                MoTa = cd.MoTa
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ChuDeFormViewModel m)
        {
            if (!ModelState.IsValid) return View(m);

            var cd = await _db.ChuDes.FindAsync(m.MaChuDe);
            if (cd == null) return NotFound();

            var ten = m.TenChuDe.Trim();
            var trung = await _db.ChuDes.AnyAsync(c => c.MaChuDe != m.MaChuDe && c.TenChuDe.ToLower() == ten.ToLower());
            if (trung)
            {
                ModelState.AddModelError(nameof(m.TenChuDe), "Tên chủ đề này đã tồn tại.");
                return View(m);
            }

            cd.TenChuDe = ten;
            cd.MoTa = string.IsNullOrWhiteSpace(m.MoTa) ? null : m.MoTa.Trim();
            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = $"Đã cập nhật chủ đề \"{ten}\".";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int maChuDe)
        {
            var cd = await _db.ChuDes.FindAsync(maChuDe);
            if (cd == null) return NotFound();

            var dangSuDung = await _db.SuKiens.AnyAsync(s => s.MaChuDe == maChuDe);
            if (dangSuDung)
            {
                TempData["Loi"] = $"Không thể xóa chủ đề \"{cd.TenChuDe}\" vì đang có sự kiện sử dụng.";
                return RedirectToAction(nameof(Index));
            }

            _db.ChuDes.Remove(cd);
            await _db.SaveChangesAsync();
            TempData["ThanhCong"] = $"Đã xóa chủ đề \"{cd.TenChuDe}\".";
            return RedirectToAction(nameof(Index));
        }
    }
}

