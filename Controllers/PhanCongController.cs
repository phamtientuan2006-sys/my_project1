using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers
{
    [Authorize(Roles = "BanToChuc,QuanTriVien")]
    public class PhanCongController : Controller
    {
        private readonly EventHubContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public PhanCongController(EventHubContext context, UserManager<IdentityUser> userManager)
        {
            _db = context;
            _userManager = userManager;
        }

        private async Task<SuKien?> LaySuKienCuaToi(int id)
        {
            var userId = _userManager.GetUserId(User);
            var laQuanTri = User.IsInRole("QuanTriVien");
            return await _db.SuKiens.FirstOrDefaultAsync(
                s => s.MaSuKien == id && (laQuanTri || s.MaNguoiToChuc == userId));
        }

        // Gán một nhân viên check-in cho sự kiện.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Them(int maSuKien, string maNhanVien)
        {
            var sk = await LaySuKienCuaToi(maSuKien);
            if (sk == null) return NotFound();

            if (string.IsNullOrWhiteSpace(maNhanVien))
            {
                TempData["Loi"] = "Vui lòng chọn một nhân viên.";
                return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = maSuKien });
            }

            // Kiểm tra ở phía máy chủ: người được chọn phải thật sự là nhân viên check-in, chưa bị khóa.
            var hopLe = await _db.NguoiDungs.AnyAsync(n =>
                n.MaNguoiDung == maNhanVien
                && n.MaVaiTroNavigation.TenVaiTro == "NhanVienCheckIn"
                && !n.BiKhoa);
            if (!hopLe)
            {
                TempData["Loi"] = "Người này không phải nhân viên check-in hợp lệ.";
                return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = maSuKien });
            }

            // Không gán trùng (CSDL cũng có ràng buộc UQ_PhanCong_SuKien_NhanVien).
            var daCo = await _db.PhanCongCheckIns
                .AnyAsync(p => p.MaSuKien == maSuKien && p.MaNhanVien == maNhanVien);
            if (daCo)
            {
                TempData["Loi"] = "Nhân viên này đã được phân công cho sự kiện.";
                return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = maSuKien });
            }

            _db.PhanCongCheckIns.Add(new PhanCongCheckIn
            {
                MaSuKien = maSuKien,
                MaNhanVien = maNhanVien,
                NgayPhanCong = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = "Đã phân công nhân viên check-in.";
            return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = maSuKien });
        }

        // Gỡ phân công.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Go(int maPhanCong)
        {
            var pc = await _db.PhanCongCheckIns
                .Include(p => p.CheckIns)       // lấy kèm các lượt check-in đã thực hiện
                .FirstOrDefaultAsync(p => p.MaPhanCong == maPhanCong);
            if (pc == null) return NotFound();

            // Chỉ chủ sự kiện hoặc quản trị viên mới được gỡ.
            var sk = await LaySuKienCuaToi(pc.MaSuKien);
            if (sk == null) return NotFound();

            // Nhân viên đã check-in cho ai đó thì không gỡ được (bảng CheckIn đang tham chiếu).
            if (pc.CheckIns.Any())
            {
                TempData["Loi"] = $"Nhân viên này đã check-in {pc.CheckIns.Count} vé nên không thể gỡ phân công.";
                return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = pc.MaSuKien });
            }

            var maSuKien = pc.MaSuKien;
            _db.PhanCongCheckIns.Remove(pc);
            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = "Đã gỡ phân công.";
            return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = maSuKien });
        }
    }
}