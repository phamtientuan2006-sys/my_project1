using Microsoft.AspNetCore.Mvc;
using EventHub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using EventHub.Services;


namespace EventHub.Controllers
{
    [Authorize(Roles = "NguoiThamDu")]
    public class DangKyController : Controller
    {
        private readonly EventHubContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IDangKyService _dangKyService;

        public DangKyController(EventHubContext context, UserManager<IdentityUser> userManager,
            IDangKyService dangKyService)
        {
            _db = context;
            _userManager = userManager;
            _dangKyService = dangKyService;
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Tao(int maSuKien)
        {
            var kq = await _dangKyService.TaoAsync(maSuKien, _userManager.GetUserId(User)!, DateTime.Now);

            if (kq.KhongTimThay) return NotFound();
            if (kq.ThanhCong)
            {
                TempData["ThanhCong"] = kq.ThongBao;
                return RedirectToAction("Index", "Ve");
            }
            TempData["Loi"] = kq.ThongBao;
            return RedirectToAction("Details", "SuKien", new { id = maSuKien });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Huy(int maSuKien)
        {
            var userId = _userManager.GetUserId(User); // id nguoi dang nhap
            var dangKy = await _db.DangKies.Include(d => d.Ve)
                .Include(d => d.MaSuKienNavigation)
                .FirstOrDefaultAsync(d => d.MaSuKien == maSuKien && d.MaNguoiDung == userId);
            if (dangKy == null || dangKy.TrangThai != "DaDangKy")
            {
                TempData["Loi"] = "Bạn chưa đăng ký sự kiện này hoặc đã hủy.";
                return RedirectToAction("ChiTiet", "SuKien", new { maSuKien = maSuKien });
            }
            
            if (dangKy.MaSuKienNavigation.TrangThaiDuyet != "DaDuyet" || dangKy.MaSuKienNavigation.TrangThaiDuyet == "DangMo")
            {
                TempData["Loi"] = "Sự kiện chưa mở đăng ký!";
                return RedirectToAction("ChiTiet", "SuKien", new { maSuKien = maSuKien });
            }
            if (dangKy.MaSuKienNavigation.ThoiGianBatDau <= DateTime.UtcNow)
            {
                TempData["Loi"] = "Sự kiện đã bắt đầu, không thể hủy đăng ký!";
                return RedirectToAction("ChiTiet", "SuKien", new { maSuKien = maSuKien });
            }

            dangKy.TrangThai = "DaHuy";
            dangKy.NgayHuy = DateTime.UtcNow;
            if (dangKy.Ve != null)
            {
                dangKy.Ve.TrangThai = "DaHuy";
            }
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                TempData["Loi"] = "Lỗi CSDL: " + (ex.InnerException?.Message ?? ex.Message);
                return RedirectToAction("ChiTiet", "SuKien", new { maSuKien = maSuKien });
            }
            TempData["ThanhCong"] = "Hủy đăng ký sự kiện thành công!";
            return RedirectToAction("Index", "Ve");
        }
        private const int KichThuocTrang = 10;

        // Trang /DangKy/CuaToi : mọi đăng ký của người đang đăng nhập (kể cả đã hủy) và trạng thái tham dự.
        public async Task<IActionResult> CuaToi(string? loc, int trang = 1)
        {
            var userId = _userManager.GetUserId(User);

            var ds = await _db.DangKies
                .Where(d => d.MaNguoiDung == userId)
                .OrderByDescending(d => d.MaSuKienNavigation.ThoiGianBatDau)
                .Select(d => new DangKyCuaToiDongViewModel
                {
                    MaDangKy = d.MaDangKy,
                    MaSuKien = d.MaSuKien,
                    TieuDe = d.MaSuKienNavigation.TieuDe,
                    DiaDiem = d.MaSuKienNavigation.DiaDiem,
                    ThoiGianBatDau = d.MaSuKienNavigation.ThoiGianBatDau,
                    ThoiGianKetThuc = d.MaSuKienNavigation.ThoiGianKetThuc,
                    TrangThaiSuKien = d.MaSuKienNavigation.TrangThai,
                    TrangThaiDangKy = d.TrangThai,
                    NgayDangKy = d.NgayDangKy,
                    NgayHuy = d.NgayHuy,
                    ThoiGianCheckIn = d.Ve != null && d.Ve.CheckIn != null
                        ? d.Ve.CheckIn.ThoiGianCheckIn : (DateTime?)null
                })
                .ToListAsync();

            // Danh sách của một người thường ngắn nên tính trạng thái và lọc ngay trong bộ nhớ.
            var bayGio = DateTime.Now;
            foreach (var r in ds) r.MaTrangThai = TrangThaiThamDu.Ma(r, bayGio);

            bool SapToi(string m) => m == "SapDienRa" || m == "ChuaCheckIn";
            bool Huy(string m) => m == "DaHuy" || m == "SuKienHuy";

            var loc2 = loc ?? "";
            IEnumerable<DangKyCuaToiDongViewModel> loe = ds;
            loe = loc2 switch
            {
                "SapToi" => ds.Where(r => SapToi(r.MaTrangThai)),
                "DaThamDu" => ds.Where(r => r.MaTrangThai == "DaThamDu"),
                "VangMat" => ds.Where(r => r.MaTrangThai == "VangMat"),
                "Huy" => ds.Where(r => Huy(r.MaTrangThai)),
                _ => ds
            };
            var daLoc = loe.ToList();

            var tongTrang = Math.Max(1, (int)Math.Ceiling(daLoc.Count / (double)KichThuocTrang));
            trang = Math.Clamp(trang, 1, tongTrang);

            return View(new DangKyCuaToiViewModel
            {
                Dong = daLoc.Skip((trang - 1) * KichThuocTrang).Take(KichThuocTrang).ToList(),
                Loc = loc2,
                Trang = trang,
                TongTrang = tongTrang,
                TongTatCa = ds.Count,
                SoSapToi = ds.Count(r => SapToi(r.MaTrangThai)),
                SoDaThamDu = ds.Count(r => r.MaTrangThai == "DaThamDu"),
                SoVangMat = ds.Count(r => r.MaTrangThai == "VangMat"),
                SoHuy = ds.Count(r => Huy(r.MaTrangThai))
            });
        }
    }
}
