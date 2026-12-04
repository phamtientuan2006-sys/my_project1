using EventHub.Models;
using EventHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers.Api
{
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "QuanTriVien")]
    public class AdminApiController : ControllerBase
    {
        private readonly EventHubContext _context;
        private readonly IThongKeService _thongKe;

        public AdminApiController(EventHubContext context, IThongKeService thongKe)
        {
            _context = context;
            _thongKe = thongKe;
        }

        // GET /api/admin/reports : thống kê toàn hệ thống
        [HttpGet("reports")]
        public async Task<IActionResult> BaoCaoHeThong() => Ok(await _thongKe.TongQuanAsync());

        // GET /api/admin/users?tuKhoa=&vaiTro=&trangThai=&trang=1
        [HttpGet("users")]
        public async Task<IActionResult> NguoiDung(string? tuKhoa, string? vaiTro, string? trangThai,
            int trang = 1, int kichThuoc = 20)
        {
            kichThuoc = Math.Clamp(kichThuoc, 1, 100);

            var q = _context.NguoiDungs.AsQueryable();
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                var k = tuKhoa.Trim();
                q = q.Where(n => n.HoTen.Contains(k) || n.Email.Contains(k));
            }
            if (!string.IsNullOrEmpty(vaiTro)) q = q.Where(n => n.MaVaiTroNavigation.TenVaiTro == vaiTro);
            if (trangThai == "HoatDong") q = q.Where(n => !n.BiKhoa);
            else if (trangThai == "BiKhoa") q = q.Where(n => n.BiKhoa);

            var tong = await q.CountAsync();
            var tongTrang = Math.Max(1, (int)Math.Ceiling(tong / (double)kichThuoc));
            trang = Math.Clamp(trang, 1, tongTrang);

            var items = await q.OrderByDescending(n => n.NgayTao)
                .Skip((trang - 1) * kichThuoc).Take(kichThuoc)
                .Select(n => new
                {
                    maNguoiDung = n.MaNguoiDung,
                    hoTen = n.HoTen,
                    email = n.Email,
                    vaiTro = n.MaVaiTroNavigation.TenVaiTro,
                    biKhoa = n.BiKhoa,
                    ngayTao = n.NgayTao
                })
                .ToListAsync();

            return Ok(new { trang, tongTrang, tong, items });
        }
    }
}