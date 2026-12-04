using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers
{
    [Authorize]   // mọi người đã đăng nhập đều có hồ sơ của riêng mình
    public class HoSoController : Controller
    {
        private readonly EventHubContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public HoSoController(EventHubContext context, UserManager<IdentityUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // Chỉ lấy hồ sơ của CHÍNH người đang đăng nhập.
        // Thứ tự: tìm theo Id Identity -> tìm theo Email -> mới tạo mới.
        private async Task<NguoiDung?> LayHoSoCuaToi()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return null;

            // 1. Tìm theo Id Identity
            var nd = await _context.NguoiDungs.Include(n => n.MaVaiTroNavigation)
                .FirstOrDefaultAsync(n => n.MaNguoiDung == user.Id);
            if (nd != null) return nd;

            // 2. Không có theo Id thì tìm theo Email (tránh vi phạm UQ_NguoiDung_Email)
            var email = (user.Email ?? user.UserName ?? "").Trim();
            if (!string.IsNullOrEmpty(email))
            {
                nd = await _context.NguoiDungs.Include(n => n.MaVaiTroNavigation)
                    .FirstOrDefaultAsync(n => n.Email == email);
                if (nd != null) return nd;
            }

            // 3. Thật sự chưa có thì mới tạo.
            // Lấy vai trò theo Identity, không có thì mặc định là người tham dự
            var tenVaiTro = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? "NguoiThamDu";
            var vaiTro = await _context.VaiTros.FirstOrDefaultAsync(v => v.TenVaiTro == tenVaiTro)
                      ?? await _context.VaiTros.FirstOrDefaultAsync(v => v.TenVaiTro == "NguoiThamDu");
            if (vaiTro == null) return null;

            nd = new NguoiDung
            {
                MaNguoiDung = user.Id,
                MaVaiTro = vaiTro.MaVaiTro,
                MaVaiTroNavigation = vaiTro,
                HoTen = user.UserName ?? user.Email ?? "Người dùng",
                Email = email,
                BiKhoa = false,
                NgayTao = DateTime.Now
            };
            _context.NguoiDungs.Add(nd);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Request khác vừa tạo xong (F5 nhanh, request kép): bỏ bản vừa add và đọc lại
                _context.Entry(nd).State = EntityState.Detached;
                nd = await _context.NguoiDungs.Include(n => n.MaVaiTroNavigation)
                    .FirstOrDefaultAsync(n => n.MaNguoiDung == user.Id || n.Email == email);
                if (nd == null) throw;
            }

            return nd;
        }

        public async Task<IActionResult> Index()
        {
            var nd = await LayHoSoCuaToi();
            if (nd == null) return NotFound();

            return View(new HoSoViewModel
            {
                Email = nd.Email,
                TenVaiTro = QuanTriController.NhanVaiTro(nd.MaVaiTroNavigation.TenVaiTro),
                HoTen = nd.HoTen,
                SoDienThoai = nd.SoDienThoai,
                AnhDaiDienHienTai = nd.AnhDaiDien
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(HoSoViewModel m)
        {
            var nd = await LayHoSoCuaToi();
            if (nd == null) return NotFound();

            m.Email = nd.Email;
            m.TenVaiTro = QuanTriController.NhanVaiTro(nd.MaVaiTroNavigation.TenVaiTro);

            string? anhMoi = null;
            if (m.AnhFile != null && m.AnhFile.Length > 0)
            {
                var (dd, loi) = await LuuAnh.LuuAsync(m.AnhFile, _env.WebRootPath, "avatar");
                if (loi != null) ModelState.AddModelError(nameof(m.AnhFile), loi);
                else anhMoi = dd;
            }

            if (!ModelState.IsValid)
            {
                LuuAnh.Xoa(anhMoi, _env.WebRootPath);
                m.AnhDaiDienHienTai = nd.AnhDaiDien;
                return View(m);
            }

            var anhCu = nd.AnhDaiDien;
            nd.HoTen = m.HoTen.Trim();
            nd.SoDienThoai = string.IsNullOrWhiteSpace(m.SoDienThoai) ? null : m.SoDienThoai.Trim();
            if (anhMoi != null) nd.AnhDaiDien = anhMoi;
            else if (m.XoaAnh) nd.AnhDaiDien = null;

            try { await _context.SaveChangesAsync(); }
            catch { LuuAnh.Xoa(anhMoi, _env.WebRootPath); throw; }

            if (nd.AnhDaiDien != anhCu) LuuAnh.Xoa(anhCu, _env.WebRootPath);

            TempData["ThanhCong"] = "Đã lưu hồ sơ.";
            return RedirectToAction(nameof(Index));
        }
    }
}