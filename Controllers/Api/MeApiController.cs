using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers.Api
{
    [ApiController]
    [Route("api/me")]
    [Authorize(Roles = "NguoiThamDu")]
    public class MeApiController : ControllerBase
    {
        private readonly EventHubContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public MeApiController(EventHubContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET /api/me/tickets : vé QR của người đang đăng nhập (chỉ đăng ký còn hiệu lực).
        [HttpGet("tickets")]
        public async Task<IActionResult> VeCuaToi()
        {
            var userId = _userManager.GetUserId(User);

            var ds = await _context.Ves
                .Where(v => v.MaDangKyNavigation.MaNguoiDung == userId
                         && v.MaDangKyNavigation.TrangThai == "DaDangKy")
                .OrderByDescending(v => v.MaDangKyNavigation.MaSuKienNavigation.ThoiGianBatDau)
                .Select(v => new
                {
                    maDangKy = v.MaDangKy,
                    maSuKien = v.MaDangKyNavigation.MaSuKien,
                    tieuDe = v.MaDangKyNavigation.MaSuKienNavigation.TieuDe,
                    diaDiem = v.MaDangKyNavigation.MaSuKienNavigation.DiaDiem,
                    thoiGianBatDau = v.MaDangKyNavigation.MaSuKienNavigation.ThoiGianBatDau,
                    trangThaiSuKien = v.MaDangKyNavigation.MaSuKienNavigation.TrangThai,
                    trangThaiVe = v.TrangThai,
                    soVe = v.SoVe
                })
                .ToListAsync();

            // Kèm đường dẫn ảnh QR (chỉ khi vé còn dùng được và sự kiện chưa hủy).
            return Ok(ds.Select(x => new
            {
                x.maDangKy,
                x.maSuKien,
                x.tieuDe,
                x.diaDiem,
                x.thoiGianBatDau,
                x.trangThaiSuKien,
                x.trangThaiVe,
                x.soVe,
                anhQr = x.trangThaiVe == "HopLe" && x.trangThaiSuKien != "DaHuy"
                    ? $"/Ve/TaiAnh?maDangKy={x.maDangKy}" : null
            }));
        }
    }
}