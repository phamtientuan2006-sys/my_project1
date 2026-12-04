using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers
{
    [Authorize(Roles = "BanToChuc,QuanTriVien")]
    public class PhienController : Controller
    {
        private readonly EventHubContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public PhienController(EventHubContext context, UserManager<IdentityUser> userManager)
        {
            _db = context;
            _userManager = userManager;
        }

        // Lấy sự kiện nếu người này là chủ sự kiện hoặc quản trị viên (không thì null).
        private async Task<SuKien?> LaySuKienCuaToi(int id)
        {
            var userId = _userManager.GetUserId(User);
            var laQuanTri = User.IsInRole("QuanTriVien");
            return await _db.SuKiens.FirstOrDefaultAsync(
                s => s.MaSuKien == id && (laQuanTri || s.MaNguoiToChuc == userId));
        }

        // Lấy phiên (kèm diễn giả và sự kiện) nếu người này có quyền với sự kiện chứa nó.
        private async Task<PhienHoiThao?> LayPhienCuaToi(int id)
        {
            var userId = _userManager.GetUserId(User);
            var laQuanTri = User.IsInRole("QuanTriVien");
            return await _db.PhienHoiThaos
                .Include(p => p.MaDienGia)
                .Include(p => p.MaSuKienNavigation)
                .FirstOrDefaultAsync(p => p.MaPhien == id
                    && (laQuanTri || p.MaSuKienNavigation.MaNguoiToChuc == userId));
        }

        // Nạp danh sách diễn giả để hiện các ô tick chọn.
        private async Task NapDienGia()
        {
            ViewBag.DienGia = await _db.DienGia.OrderBy(d => d.HoTen).ToListAsync();
        }

        // Sự kiện đã kết thúc hoặc đã hủy thì không cho thêm/sửa phiên.
        private static bool DuocPhepSua(SuKien sk) => sk.TrangThai != "KetThuc" && sk.TrangThai != "DaHuy";

        // Phiên phải nằm gọn trong thời gian của sự kiện; nếu không thì thêm lỗi vào form.
        private void KiemTraTrongSuKien(PhienFormViewModel m, SuKien sk)
        {
            if (m.ThoiGianBatDau < sk.ThoiGianBatDau || m.ThoiGianBatDau > sk.ThoiGianKetThuc)
                ModelState.AddModelError(nameof(m.ThoiGianBatDau),
                    $"Giờ bắt đầu phải nằm trong sự kiện ({sk.ThoiGianBatDau:dd/MM/yyyy HH:mm} - {sk.ThoiGianKetThuc:dd/MM/yyyy HH:mm}).");
            if (m.ThoiGianKetThuc > sk.ThoiGianKetThuc)
                ModelState.AddModelError(nameof(m.ThoiGianKetThuc),
                    "Giờ kết thúc không được muộn hơn giờ kết thúc của sự kiện.");
        }

        // ===== THÊM PHIÊN =====
        public async Task<IActionResult> Create(int maSuKien)      // GET
        {
            var sk = await LaySuKienCuaToi(maSuKien);
            if (sk == null) return NotFound();
            if (!DuocPhepSua(sk))
            {
                TempData["Loi"] = "Sự kiện đã kết thúc hoặc đã hủy nên không thể thêm phiên.";
                return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = maSuKien });
            }

            await NapDienGia();
            return View(new PhienFormViewModel
            {
                MaSuKien = maSuKien,
                ThoiGianBatDau = sk.ThoiGianBatDau,                 // gợi ý sẵn: bắt đầu cùng sự kiện
                ThoiGianKetThuc = sk.ThoiGianBatDau.AddHours(1)     // và kéo dài 1 giờ
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PhienFormViewModel m)   // POST
        {
            var sk = await LaySuKienCuaToi(m.MaSuKien);
            if (sk == null) return NotFound();
            if (!DuocPhepSua(sk)) return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = m.MaSuKien });

            KiemTraTrongSuKien(m, sk);
            if (!ModelState.IsValid)
            {
                await NapDienGia();
                return View(m);
            }

            var phien = new PhienHoiThao
            {
                MaSuKien = m.MaSuKien,
                TieuDe = m.TieuDe.Trim(),
                MoTa = m.MoTa,
                PhongHop = m.PhongHop,
                ThoiGianBatDau = m.ThoiGianBatDau,
                ThoiGianKetThuc = m.ThoiGianKetThuc
            };

            // Lấy các diễn giả được tick rồi gắn vào phiên. EF tự ghi vào bảng nối PhienDienGia.
            var dienGias = await _db.DienGia
                .Where(d => m.DienGiaIds.Contains(d.MaDienGia))
                .ToListAsync();
            foreach (var d in dienGias) phien.MaDienGia.Add(d);

            _db.PhienHoiThaos.Add(phien);
            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = "Đã thêm phiên hội thảo.";
            return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = m.MaSuKien });
        }

        // ===== SỬA PHIÊN =====
        public async Task<IActionResult> Edit(int id)      // GET
        {
            var phien = await LayPhienCuaToi(id);
            if (phien == null) return NotFound();
            if (!DuocPhepSua(phien.MaSuKienNavigation))
            {
                TempData["Loi"] = "Sự kiện đã kết thúc hoặc đã hủy nên không thể sửa phiên.";
                return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = phien.MaSuKien });
            }

            await NapDienGia();
            return View(new PhienFormViewModel
            {
                MaPhien = phien.MaPhien,
                MaSuKien = phien.MaSuKien,
                TieuDe = phien.TieuDe,
                MoTa = phien.MoTa,
                PhongHop = phien.PhongHop,
                ThoiGianBatDau = phien.ThoiGianBatDau,
                ThoiGianKetThuc = phien.ThoiGianKetThuc,
                DienGiaIds = phien.MaDienGia.Select(d => d.MaDienGia).ToList()   // các diễn giả đang được chọn
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PhienFormViewModel m)   // POST
        {
            var phien = await LayPhienCuaToi(m.MaPhien);
            if (phien == null) return NotFound();
            if (!DuocPhepSua(phien.MaSuKienNavigation))
                return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = phien.MaSuKien });

            m.MaSuKien = phien.MaSuKien;    // luôn lấy mã sự kiện từ CSDL, không tin giá trị form gửi lên
            KiemTraTrongSuKien(m, phien.MaSuKienNavigation);
            if (!ModelState.IsValid)
            {
                await NapDienGia();
                return View(m);
            }

            phien.TieuDe = m.TieuDe.Trim();
            phien.MoTa = m.MoTa;
            phien.PhongHop = m.PhongHop;
            phien.ThoiGianBatDau = m.ThoiGianBatDau;
            phien.ThoiGianKetThuc = m.ThoiGianKetThuc;

            // Đồng bộ diễn giả: gỡ người không còn được chọn, thêm người mới được chọn.
            foreach (var d in phien.MaDienGia.Where(d => !m.DienGiaIds.Contains(d.MaDienGia)).ToList())
                phien.MaDienGia.Remove(d);

            var daCo = phien.MaDienGia.Select(d => d.MaDienGia).ToList();
            var canThem = await _db.DienGia
                .Where(d => m.DienGiaIds.Contains(d.MaDienGia) && !daCo.Contains(d.MaDienGia))
                .ToListAsync();
            foreach (var d in canThem) phien.MaDienGia.Add(d);

            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = "Đã lưu phiên hội thảo.";
            return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = phien.MaSuKien });
        }

        // ===== XÓA PHIÊN =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Xoa(int maPhien)
        {
            var phien = await LayPhienCuaToi(maPhien);
            if (phien == null) return NotFound();
            var maSuKien = phien.MaSuKien;

            // Phiên đã Include diễn giả nên khi xóa, EF xóa luôn các dòng liên quan ở bảng nối PhienDienGia.
            _db.PhienHoiThaos.Remove(phien);
            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = "Đã xóa phiên hội thảo.";
            return RedirectToAction("ChiTiet", "QuanLySuKien", new { id = maSuKien });
        }
    }
}