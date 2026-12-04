using Microsoft.AspNetCore.Mvc;
using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EventHub.Services;
namespace EventHub.Controllers
{
    [Authorize(Roles = "NhanVienCheckIn")]
    public class CheckInController : Controller
    {
        private readonly EventHubContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ICheckInService _checkInService;

        public CheckInController(EventHubContext context, UserManager<IdentityUser> userManager,
            ICheckInService checkInService)
        {
            _db = context;
            _userManager = userManager;
            _checkInService = checkInService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XacNhan(int maSuKien, string soVe, string hinhThuc, string? lyDo)
        {
            var kq = await _checkInService.XacNhanAsync(maSuKien, _userManager.GetUserId(User)!,
                soVe, hinhThuc, lyDo, DateTime.Now);
            return Json(new { thanhCong = kq.ThanhCong, thongBao = kq.ThongBao, hoTen = kq.HoTen });
        }

        // Trang chứa màn hình React quét vé.
        public async Task<IActionResult> QuetReact(int maSuKien)
        {
            if (await LayPhanCong(maSuKien) == null) return Forbid();
            var suKien = await _db.SuKiens.FindAsync(maSuKien);
            if (suKien == null) return NotFound();
            return View(suKien);
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var dsSuKien = await _db.PhanCongCheckIns
                .Where(p => p.MaNhanVien == userId)
                .Select(p => p.MaSuKienNavigation)
                .OrderBy(s => s.ThoiGianBatDau)
                .ToListAsync();
            return View(dsSuKien);
        }
        public async Task<IActionResult> Quet(int maSuKien)
        {
            if (await LayPhanCong(maSuKien) == null)
            {
                return Forbid();
            }
            var suKien = await _db.SuKiens.FirstOrDefaultAsync(s => s.MaSuKien == maSuKien);
            if (suKien == null)
            {
                return NotFound();
            }
            return View(suKien);
        }
       
       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TimKiem(int maSuKien, string tuKhoa)
        {
            if (await LayPhanCong(maSuKien) == null) return Forbid();

            tuKhoa = (tuKhoa ?? "").Trim();
            if (tuKhoa.Length < 2) return Json(new object[0]);   // gõ ít hơn 2 ký tự thì chưa tìm

            var ketQua = await _db.Ves
                .Where(v => v.MaDangKyNavigation.MaSuKien == maSuKien
                         && v.MaDangKyNavigation.TrangThai == "DaDangKy"
                         && (v.MaDangKyNavigation.MaNguoiDungNavigation.HoTen.Contains(tuKhoa)
                          || v.MaDangKyNavigation.MaNguoiDungNavigation.Email.Contains(tuKhoa)))
                .Take(20)                                         // tối đa 20 kết quả
                .Select(v => new
                {
                    hoTen = v.MaDangKyNavigation.MaNguoiDungNavigation.HoTen,
                    email = v.MaDangKyNavigation.MaNguoiDungNavigation.Email,
                    soVe = v.SoVe,
                    trangThai = v.TrangThai
                })
                .ToListAsync();

            return Json(ketQua);
        }
        //ham phu
        private async Task<PhanCongCheckIn?> LayPhanCong(int maSuKien)
        {
            var userId = _userManager.GetUserId(User);
            return await _db.PhanCongCheckIns
                .FirstOrDefaultAsync(p => p.MaSuKien == maSuKien && p.MaNhanVien == userId);
        }
        private JsonResult KetQua(bool thanhCong, string thongBao, string? hoTen = null)
        {
            return Json(new { thanhCong, thongBao, hoTen });
        }
    } 
}
