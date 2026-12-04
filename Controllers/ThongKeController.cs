using EventHub.Models;
using EventHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers
{
    [Authorize(Roles = "BanToChuc,QuanTriVien")]
    public class ThongKeController : Controller
    {
        private readonly EventHubContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IThongKeService _thongKe;

        public ThongKeController(EventHubContext context, UserManager<IdentityUser> userManager,
            IThongKeService thongKe)
        {
            _context = context;
            _userManager = userManager;
            _thongKe = thongKe;
        }

        private async Task<SuKien?> LaySuKienCuaToi(int id)
        {
            var userId = _userManager.GetUserId(User);
            var laQuanTri = User.IsInRole("QuanTriVien");
            return await _context.SuKiens.FirstOrDefaultAsync(
                s => s.MaSuKien == id && (laQuanTri || s.MaNguoiToChuc == userId));
        }

        public async Task<IActionResult> TheoSuKien(int maSuKien)
        {
            var sk = await LaySuKienCuaToi(maSuKien);
            if (sk == null) return NotFound();
            return View(await _thongKe.TheoSuKienAsync(sk));
        }

        [Authorize(Roles = "QuanTriVien")]
        public async Task<IActionResult> TongQuan() => View(await _thongKe.TongQuanAsync());
    }
}