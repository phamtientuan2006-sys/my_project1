using Microsoft.AspNetCore.Mvc;
using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using EventHub.Data;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using Microsoft.IdentityModel.Tokens;

namespace EventHub.Controllers
{
    [Authorize(Roles = "NguoiThamDu")]
    public class VeController : Controller
    {
        private readonly EventHubContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        public VeController(EventHubContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);   // Id người đang đăng nhập

            var danhSachVe = await _db.Ves
                // Vé của người này, và lần đăng ký tương ứng chưa bị hủy.
                // Chú ý: trạng thái "DaDangKy" thuộc về DangKy (v.MaDangKyNavigation), không phải Ve.
                .Where(v => v.MaDangKyNavigation.MaNguoiDung == userId
                         && v.MaDangKyNavigation.TrangThai == "DaDangKy")
                // Sự kiện bắt đầu muộn nhất (sắp diễn ra) xếp lên đầu.
                .OrderByDescending(v => v.MaDangKyNavigation.MaSuKienNavigation.ThoiGianBatDau)
                .Select(v => new VeViewModel
                {
                    MaDangKy = v.MaDangKy,
                    MaSuKien = v.MaDangKyNavigation.MaSuKien,
                    TieuDe = v.MaDangKyNavigation.MaSuKienNavigation.TieuDe,
                    DiaDiem = v.MaDangKyNavigation.MaSuKienNavigation.DiaDiem,
                    ThoiGianBatDau = v.MaDangKyNavigation.MaSuKienNavigation.ThoiGianBatDau,
                    SoVe = v.SoVe,
                    TrangThaiVe = v.TrangThai,
                    TrangThaiSuKien = v.MaDangKyNavigation.MaSuKienNavigation.TrangThai
                })
                .ToListAsync();

            foreach (var ve in danhSachVe)
            {
                ve.QrBase64 = GenerateQrCode(ve.SoVe);
            }
            return View(danhSachVe);
        }
        private string GenerateQrCode(string noiDung)
        {
            using var qrGenerator = new QRCodeGenerator();
            using var data= qrGenerator.CreateQrCode(noiDung,QRCodeGenerator.ECCLevel.Q);
            var png= new PngByteQRCode(data).GetGraphic(20) ;
            return $"data:image/png;base64,{Convert.ToBase64String(png)}";

        }
        // Tải ảnh QR của vé về máy. Chỉ chủ vé, vé còn hợp lệ và sự kiện chưa hủy.
        public async Task<IActionResult> TaiAnh(int maDangKy)
        {
            var userId = _userManager.GetUserId(User);

            var soVe = await _db.Ves
                .Where(v => v.MaDangKy == maDangKy
                         && v.MaDangKyNavigation.MaNguoiDung == userId
                         && v.MaDangKyNavigation.TrangThai == "DaDangKy"
                         && v.TrangThai == "HopLe"
                         && v.MaDangKyNavigation.MaSuKienNavigation.TrangThai != "DaHuy")
                .Select(v => v.SoVe)
                .FirstOrDefaultAsync();
            if (soVe == null) return NotFound();

            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(soVe, QRCodeGenerator.ECCLevel.Q);
            var png = new PngByteQRCode(data).GetGraphic(20);

            Response.Headers["Cache-Control"] = "no-store";   // không cho trình duyệt/proxy lưu bộ nhớ đệm mã vé
            return File(png, "image/png", $"ve-su-kien-{maDangKy}.png");
        }
    }
}
