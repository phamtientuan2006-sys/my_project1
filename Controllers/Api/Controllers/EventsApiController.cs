using EventHub.Models;
using EventHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers.Api
{
    public class CheckInRequest
    {
        public string? SoVe { get; set; }
        public string? HinhThuc { get; set; }   // "QR" hoặc "ThuCong"
        public string? LyDo { get; set; }
    }

    [ApiController]
    [Route("api/events")]
    [AutoValidateAntiforgeryToken]   // mọi yêu cầu POST phải kèm header RequestVerificationToken
    public class EventsApiController : ControllerBase
    {
        private readonly EventHubContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IDangKyService _dangKyService;
        private readonly ICheckInService _checkInService;
        private readonly IThongKeService _thongKe;

        public EventsApiController(EventHubContext context, UserManager<IdentityUser> userManager,
            IDangKyService dangKyService, ICheckInService checkInService, IThongKeService thongKe)
        {
            _context = context;
            _userManager = userManager;
            _dangKyService = dangKyService;
            _checkInService = checkInService;
            _thongKe = thongKe;
        }

        // GET /api/events?tuKhoa=&maChuDe=&trang=1&kichThuoc=12   (công khai)
        [HttpGet]
        public async Task<IActionResult> DanhSach(string? tuKhoa, int? maChuDe, int trang = 1, int kichThuoc = 12)
        {
            kichThuoc = Math.Clamp(kichThuoc, 1, 50);

            var q = _context.SuKiens.Where(s => s.TrangThaiDuyet == "DaDuyet" && s.TrangThai != "Nhap");
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                var k = tuKhoa.Trim();
                q = q.Where(s => s.TieuDe.Contains(k) || (s.DiaDiem != null && s.DiaDiem.Contains(k)));
            }
            if (maChuDe.HasValue && maChuDe.Value > 0) q = q.Where(s => s.MaChuDe == maChuDe.Value);

            var tong = await q.CountAsync();
            var tongTrang = Math.Max(1, (int)Math.Ceiling(tong / (double)kichThuoc));
            trang = Math.Clamp(trang, 1, tongTrang);

            var items = await q.OrderByDescending(s => s.ThoiGianBatDau)
                .Skip((trang - 1) * kichThuoc).Take(kichThuoc)
                .Select(s => new
                {
                    maSuKien = s.MaSuKien,
                    tieuDe = s.TieuDe,
                    diaDiem = s.DiaDiem,
                    anhBia = s.AnhBia,
                    tenChuDe = s.MaChuDeNavigation.TenChuDe,
                    thoiGianBatDau = s.ThoiGianBatDau,
                    thoiGianKetThuc = s.ThoiGianKetThuc,
                    trangThai = s.TrangThai,
                    sucChua = s.SucChua,
                    soChoConLai = s.SucChua - s.DangKies.Count(d => d.TrangThai == "DaDangKy")
                })
                .ToListAsync();

            return Ok(new { trang, tongTrang, tong, items });
        }

        // POST /api/events/{id}/registrations   (Người tham dự)
        [HttpPost("{id:int}/registrations")]
        [Authorize(Roles = "NguoiThamDu")]
        public async Task<IActionResult> TaoDangKy(int id)
        {
            var kq = await _dangKyService.TaoAsync(id, _userManager.GetUserId(User)!, DateTime.Now);
            var body = new { thanhCong = kq.ThanhCong, thongBao = kq.ThongBao, maDangKy = kq.MaDangKy, daCoDangKy = kq.DaCoDangKy };

            if (kq.KhongTimThay) return NotFound(body);
            if (!kq.ThanhCong) return Conflict(body);   // hết chỗ, hết hạn, chưa mở...
            return Ok(body);
        }

        // POST /api/events/{id}/checkins   (Nhân viên được phân công)
        // Kết quả quét luôn trả 200; thanhCong=false nghĩa là vé bị từ chối vì lý do nghiệp vụ.
        [HttpPost("{id:int}/checkins")]
        [Authorize(Roles = "NhanVienCheckIn")]
        public async Task<IActionResult> XacNhanCheckIn(int id, [FromBody] CheckInRequest req)
        {
            var kq = await _checkInService.XacNhanAsync(id, _userManager.GetUserId(User)!,
                req.SoVe, req.HinhThuc, req.LyDo, DateTime.Now);
            return Ok(new { thanhCong = kq.ThanhCong, thongBao = kq.ThongBao, hoTen = kq.HoTen });
        }

        // GET /api/events/{id}/checkins/search?tuKhoa=   (tìm người để check-in thủ công)
        [HttpGet("{id:int}/checkins/search")]
        [Authorize(Roles = "NhanVienCheckIn")]
        public async Task<IActionResult> TimNguoiThamDu(int id, string? tuKhoa)
        {
            var userId = _userManager.GetUserId(User);
            var duocPhanCong = await _context.PhanCongCheckIns
                .AnyAsync(p => p.MaSuKien == id && p.MaNhanVien == userId);
            if (!duocPhanCong) return Forbid();

            tuKhoa = (tuKhoa ?? "").Trim();
            if (tuKhoa.Length < 2) return Ok(Array.Empty<object>());

            var ds = await _context.Ves
                .Where(v => v.MaDangKyNavigation.MaSuKien == id
                         && v.MaDangKyNavigation.TrangThai == "DaDangKy"
                         && (v.MaDangKyNavigation.MaNguoiDungNavigation.HoTen.Contains(tuKhoa)
                          || v.MaDangKyNavigation.MaNguoiDungNavigation.Email.Contains(tuKhoa)))
                .Take(20)
                .Select(v => new
                {
                    hoTen = v.MaDangKyNavigation.MaNguoiDungNavigation.HoTen,
                    email = v.MaDangKyNavigation.MaNguoiDungNavigation.Email,
                    soVe = v.SoVe,
                    trangThai = v.TrangThai
                })
                .ToListAsync();
            return Ok(ds);
        }

        // GET /api/events/{id}/reports   (Ban tổ chức của sự kiện, hoặc Admin)
        [HttpGet("{id:int}/reports")]
        [Authorize(Roles = "BanToChuc,QuanTriVien")]
        public async Task<IActionResult> BaoCao(int id)
        {
            var userId = _userManager.GetUserId(User);
            var laQuanTri = User.IsInRole("QuanTriVien");
            var sk = await _context.SuKiens.FirstOrDefaultAsync(
                s => s.MaSuKien == id && (laQuanTri || s.MaNguoiToChuc == userId));
            if (sk == null) return NotFound();

            var vm = await _thongKe.TheoSuKienAsync(sk);
            return Ok(new
            {
                maSuKien = sk.MaSuKien,
                tieuDe = sk.TieuDe,
                sucChua = sk.SucChua,
                vm.TongDangKy,
                vm.DaCheckIn,
                vm.ChuaCheckIn,
                vm.DaHuy,
                vm.CheckInQr,
                vm.CheckInThuCong,
                vm.TyLeThamDu,
                vm.TyLeLapDay,
                vm.NhanGio,
                vm.SoCheckInTheoGio,
                vm.TheoNhanVien
            });
        }
    }
}