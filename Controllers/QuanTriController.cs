using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers
{
    [Authorize(Roles = "QuanTriVien")]
    public class QuanTriController : Controller
    {
        private const int KichThuocTrang = 20;
        private static readonly string[] VaiTroKhiTao = { "BanToChuc", "NhanVienCheckIn", "QuanTriVien" };
        private static readonly string[] TatCaVaiTro = { "QuanTriVien", "BanToChuc", "NhanVienCheckIn", "NguoiThamDu" };

        private readonly EventHubContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<QuanTriController> _logger;

        public QuanTriController(EventHubContext context, UserManager<IdentityUser> userManager,
            ILogger<QuanTriController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        public static string NhanVaiTro(string? s) => s switch
        {
            "QuanTriVien" => "Quản trị viên",
            "BanToChuc" => "Ban tổ chức",
            "NhanVienCheckIn" => "Nhân viên check-in",
            "NguoiThamDu" => "Người tham dự",
            _ => s ?? ""
        };

        private static List<SelectListItem> DsVaiTro(IEnumerable<string> ten, string? chon) =>
            ten.Select(t => new SelectListItem(NhanVaiTro(t), t, t == chon)).ToList();

        // Ghi nhật ký thao tác quản trị vào log của ứng dụng.
        private void GhiLog(string hanhDong, string doiTuong) =>
            _logger.LogInformation("QUAN TRI: {Admin} - {HanhDong} - {DoiTuong}", User.Identity?.Name, hanhDong, doiTuong);

        // ===== DANH SÁCH, TÌM KIẾM, LỌC =====
        public async Task<IActionResult> Index(string? tuKhoa, string? vaiTro, string? trangThai, int trang = 1)
        {
            var q = _context.NguoiDungs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                var k = tuKhoa.Trim();
                q = q.Where(n => n.HoTen.Contains(k) || n.Email.Contains(k));
            }
            if (!string.IsNullOrEmpty(vaiTro))
                q = q.Where(n => n.MaVaiTroNavigation.TenVaiTro == vaiTro);
            if (trangThai == "HoatDong") q = q.Where(n => !n.BiKhoa);
            else if (trangThai == "BiKhoa") q = q.Where(n => n.BiKhoa);

            var tongSoDong = await q.CountAsync();
            var tongTrang = Math.Max(1, (int)Math.Ceiling(tongSoDong / (double)KichThuocTrang));
            trang = Math.Clamp(trang, 1, tongTrang);

            var dong = await q
                .OrderByDescending(n => n.NgayTao)
                .Skip((trang - 1) * KichThuocTrang)
                .Take(KichThuocTrang)
                .Select(n => new TaiKhoanDongViewModel
                {
                    MaNguoiDung = n.MaNguoiDung,
                    HoTen = n.HoTen,
                    Email = n.Email,
                    SoDienThoai = n.SoDienThoai,
                    TenVaiTro = n.MaVaiTroNavigation.TenVaiTro,
                    BiKhoa = n.BiKhoa,
                    NgayTao = n.NgayTao
                })
                .ToListAsync();

            ViewBag.AdminId = _userManager.GetUserId(User);          // để ẩn nút khóa/sửa của chính mình
            ViewBag.DsVaiTro = DsVaiTro(TatCaVaiTro, vaiTro);

            return View(new DanhSachTaiKhoanViewModel
            {
                Dong = dong,
                TuKhoa = tuKhoa,
                VaiTro = vaiTro,
                TrangThai = trangThai,
                Trang = trang,
                TongTrang = tongTrang,
                TongSoDong = tongSoDong
            });
        }

        // ===== TẠO TÀI KHOẢN =====
        public IActionResult Create()
        {
            ViewBag.DsVaiTro = DsVaiTro(VaiTroKhiTao, "BanToChuc");
            return View(new TaoTaiKhoanViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TaoTaiKhoanViewModel m)
        {
            m.Email = m.Email?.Trim() ?? "";

            if (!VaiTroKhiTao.Contains(m.VaiTro))
                ModelState.AddModelError(nameof(m.VaiTro), "Vai trò không hợp lệ");

            if (await _userManager.FindByEmailAsync(m.Email) != null
                || await _context.NguoiDungs.AnyAsync(n => n.Email == m.Email))
                ModelState.AddModelError(nameof(m.Email), "Email này đã được sử dụng");

            if (!ModelState.IsValid)
            {
                ViewBag.DsVaiTro = DsVaiTro(VaiTroKhiTao, m.VaiTro);
                return View(m);
            }

            // 1. Tạo tài khoản đăng nhập (Identity), xác nhận email sẵn.
            var user = new IdentityUser { UserName = m.Email, Email = m.Email, EmailConfirmed = true };
            var kq = await _userManager.CreateAsync(user, m.MatKhau);
            if (!kq.Succeeded)
            {
                foreach (var e in kq.Errors) ModelState.AddModelError(string.Empty, e.Description);
                ViewBag.DsVaiTro = DsVaiTro(VaiTroKhiTao, m.VaiTro);
                return View(m);
            }

            // 2. Gán vai trò.
            var kqRole = await _userManager.AddToRoleAsync(user, m.VaiTro);
            if (!kqRole.Succeeded)
            {
                await _userManager.DeleteAsync(user);   // hoàn tác để không để lại tài khoản dở dang
                ModelState.AddModelError(string.Empty, "Không gán được vai trò. Hãy chạy ứng dụng lại để tạo vai trò.");
                ViewBag.DsVaiTro = DsVaiTro(VaiTroKhiTao, m.VaiTro);
                return View(m);
            }

            // 3. Tạo hồ sơ NguoiDung (dùng chung Id với Identity).
            var maVaiTro = await _context.VaiTros.Where(v => v.TenVaiTro == m.VaiTro)
                .Select(v => v.MaVaiTro).FirstAsync();
            try
            {
                _context.NguoiDungs.Add(new NguoiDung
                {
                    MaNguoiDung = user.Id,
                    MaVaiTro = maVaiTro,
                    HoTen = m.HoTen.Trim(),
                    Email = m.Email,
                    SoDienThoai = string.IsNullOrWhiteSpace(m.SoDienThoai) ? null : m.SoDienThoai.Trim(),
                    BiKhoa = false,
                    NgayTao = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                await _userManager.DeleteAsync(user);   // hoàn tác tài khoản đăng nhập
                ModelState.AddModelError(string.Empty, "Không tạo được hồ sơ người dùng, vui lòng thử lại.");
                ViewBag.DsVaiTro = DsVaiTro(VaiTroKhiTao, m.VaiTro);
                return View(m);
            }

            GhiLog("Tạo tài khoản", $"{m.Email} ({m.VaiTro})");
            TempData["ThanhCong"] = $"Đã tạo tài khoản {m.Email}. Hãy gửi mật khẩu tạm cho người dùng.";
            return RedirectToAction(nameof(Index));
        }

        // ===== SỬA TÀI KHOẢN / ĐỔI VAI TRÒ =====
        public async Task<IActionResult> Edit(string id)
        {
            var nd = await _context.NguoiDungs.Include(n => n.MaVaiTroNavigation)
                .FirstOrDefaultAsync(n => n.MaNguoiDung == id);
            if (nd == null) return NotFound();

            ViewBag.DsVaiTro = DsVaiTro(TatCaVaiTro, nd.MaVaiTroNavigation.TenVaiTro);
            ViewBag.LaChinhMinh = nd.MaNguoiDung == _userManager.GetUserId(User);
            return View(new SuaTaiKhoanViewModel
            {
                MaNguoiDung = nd.MaNguoiDung,
                Email = nd.Email,
                HoTen = nd.HoTen,
                SoDienThoai = nd.SoDienThoai,
                VaiTro = nd.MaVaiTroNavigation.TenVaiTro
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SuaTaiKhoanViewModel m)
        {
            var nd = await _context.NguoiDungs.Include(n => n.MaVaiTroNavigation)
                .FirstOrDefaultAsync(n => n.MaNguoiDung == m.MaNguoiDung);
            var user = await _userManager.FindByIdAsync(m.MaNguoiDung);
            if (nd == null || user == null) return NotFound();

            m.Email = nd.Email;
            var laChinhMinh = nd.MaNguoiDung == _userManager.GetUserId(User);
            var vaiTroCu = nd.MaVaiTroNavigation.TenVaiTro;
            var doiVaiTro = m.VaiTro != vaiTroCu;

            if (!TatCaVaiTro.Contains(m.VaiTro))
                ModelState.AddModelError(nameof(m.VaiTro), "Vai trò không hợp lệ");

            if (doiVaiTro && ModelState.IsValid)
            {
                if (laChinhMinh)
                    ModelState.AddModelError(nameof(m.VaiTro), "Bạn không thể tự đổi vai trò của chính mình.");

                if (m.VaiTro != "BanToChuc" && m.VaiTro != "QuanTriVien"
                    && await _context.SuKiens.AnyAsync(s => s.MaNguoiToChuc == nd.MaNguoiDung))
                    ModelState.AddModelError(nameof(m.VaiTro),
                        "Người này đang tổ chức sự kiện, chỉ được đổi sang Ban tổ chức hoặc Quản trị viên.");

                if (m.VaiTro != "NhanVienCheckIn"
                    && await _context.PhanCongCheckIns.AnyAsync(p => p.MaNhanVien == nd.MaNguoiDung))
                    ModelState.AddModelError(nameof(m.VaiTro),
                        "Người này đang được phân công check-in. Hãy gỡ phân công, hoặc dùng chức năng khóa tài khoản.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.DsVaiTro = DsVaiTro(TatCaVaiTro, m.VaiTro);
                ViewBag.LaChinhMinh = laChinhMinh;
                return View(m);
            }

            nd.HoTen = m.HoTen.Trim();
            nd.SoDienThoai = string.IsNullOrWhiteSpace(m.SoDienThoai) ? null : m.SoDienThoai.Trim();

            if (doiVaiTro)
            {
                // Đổi vai trò trong Identity (nơi quyết định quyền truy cập thật).
                var rolesCu = await _userManager.GetRolesAsync(user);
                await _userManager.RemoveFromRolesAsync(user, rolesCu);
                var kq = await _userManager.AddToRoleAsync(user, m.VaiTro);
                if (!kq.Succeeded)
                {
                    await _userManager.AddToRolesAsync(user, rolesCu);   // trả lại vai trò cũ
                    ModelState.AddModelError(string.Empty, "Không đổi được vai trò.");
                    ViewBag.DsVaiTro = DsVaiTro(TatCaVaiTro, vaiTroCu);
                    ViewBag.LaChinhMinh = laChinhMinh;
                    return View(m);
                }
                nd.MaVaiTro = await _context.VaiTros.Where(v => v.TenVaiTro == m.VaiTro)
                    .Select(v => v.MaVaiTro).FirstAsync();
                await _userManager.UpdateSecurityStampAsync(user);   // buộc người đó đăng nhập lại để nhận quyền mới
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                if (doiVaiTro)   // đồng bộ lại vai trò cũ nếu lưu CSDL thất bại
                {
                    await _userManager.RemoveFromRoleAsync(user, m.VaiTro);
                    await _userManager.AddToRoleAsync(user, vaiTroCu);
                }
                ModelState.AddModelError(string.Empty, "Không lưu được thay đổi, vui lòng thử lại.");
                ViewBag.DsVaiTro = DsVaiTro(TatCaVaiTro, vaiTroCu);
                ViewBag.LaChinhMinh = laChinhMinh;
                return View(m);
            }

            GhiLog(doiVaiTro ? "Sửa tài khoản + đổi vai trò" : "Sửa tài khoản",
                   doiVaiTro ? $"{nd.Email}: {vaiTroCu} -> {m.VaiTro}" : nd.Email);
            TempData["ThanhCong"] = "Đã lưu thay đổi.";
            return RedirectToAction(nameof(Index));
        }

        // ===== KHÓA / MỞ KHÓA =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KhoaMo(string maNguoiDung, bool khoa)
        {
            if (maNguoiDung == _userManager.GetUserId(User))
            {
                TempData["Loi"] = "Bạn không thể tự khóa chính mình.";
                return RedirectToAction(nameof(Index));
            }

            var nd = await _context.NguoiDungs.FirstOrDefaultAsync(n => n.MaNguoiDung == maNguoiDung);
            var user = await _userManager.FindByIdAsync(maNguoiDung);
            if (nd == null || user == null) return NotFound();

            if (khoa)
            {
                nd.BiKhoa = true;
                await _userManager.SetLockoutEnabledAsync(user, true);
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);   // khóa vô thời hạn
                await _userManager.UpdateSecurityStampAsync(user);                          // đăng xuất các phiên đang mở
            }
            else
            {
                nd.BiKhoa = false;
                await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);
            }
            await _context.SaveChangesAsync();

            GhiLog(khoa ? "Khóa tài khoản" : "Mở khóa tài khoản", nd.Email);
            TempData["ThanhCong"] = khoa ? $"Đã khóa tài khoản {nd.Email}." : $"Đã mở khóa tài khoản {nd.Email}.";
            return RedirectToAction(nameof(Index));
        }

        // ===== ĐẶT LẠI MẬT KHẨU =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DatLaiMatKhau(string maNguoiDung, string matKhauMoi)
        {
            var user = await _userManager.FindByIdAsync(maNguoiDung);
            if (user == null) return NotFound();

            if (string.IsNullOrWhiteSpace(matKhauMoi))
            {
                TempData["Loi"] = "Vui lòng nhập mật khẩu mới.";
                return RedirectToAction(nameof(Edit), new { id = maNguoiDung });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var kq = await _userManager.ResetPasswordAsync(user, token, matKhauMoi);
            if (!kq.Succeeded)
            {
                TempData["Loi"] = string.Join(" ", kq.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Edit), new { id = maNguoiDung });
            }

            GhiLog("Đặt lại mật khẩu", user.Email ?? maNguoiDung);
            TempData["ThanhCong"] = "Đã đặt lại mật khẩu. Hãy gửi mật khẩu mới cho người dùng.";
            return RedirectToAction(nameof(Edit), new { id = maNguoiDung });
        }
    }
}