using System.Text;
using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers
{
    [Authorize(Roles = "BanToChuc,QuanTriVien")]
    public class NguoiThamDuController : Controller
    {
        private const int KichThuocTrang = 20;

        private readonly EventHubContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public NguoiThamDuController(EventHubContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<SuKien?> LaySuKienCuaToi(int id)
        {
            var userId = _userManager.GetUserId(User);
            var laQuanTri = User.IsInRole("QuanTriVien");
            return await _context.SuKiens.FirstOrDefaultAsync(
                s => s.MaSuKien == id && (laQuanTri || s.MaNguoiToChuc == userId));
        }

        private IQueryable<DangKy> Loc(int maSuKien, string? tuKhoa, string? trangThai)
        {
            var q = _context.DangKies.Where(d => d.MaSuKien == maSuKien);

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                var k = tuKhoa.Trim();
                q = q.Where(d => d.MaNguoiDungNavigation.HoTen.Contains(k)
                              || d.MaNguoiDungNavigation.Email.Contains(k));
            }

            return trangThai switch
            {
                "DaDangKy" => q.Where(d => d.TrangThai == "DaDangKy"),
                "DaHuy" => q.Where(d => d.TrangThai == "DaHuy"),
                "DaCheckIn" => q.Where(d => d.TrangThai == "DaDangKy" && d.Ve != null && d.Ve.CheckIn != null),
                "ChuaCheckIn" => q.Where(d => d.TrangThai == "DaDangKy" && (d.Ve == null || d.Ve.CheckIn == null)),
                _ => q
            };
        }

        private static IQueryable<NguoiThamDuDongViewModel> ChieuRaDong(IQueryable<DangKy> q) =>
            q.OrderByDescending(d => d.NgayDangKy)
             .Select(d => new NguoiThamDuDongViewModel
             {
                 MaDangKy = d.MaDangKy,
                 HoTen = d.MaNguoiDungNavigation.HoTen,
                 Email = d.MaNguoiDungNavigation.Email,
                 SoDienThoai = d.MaNguoiDungNavigation.SoDienThoai,
                 NgayDangKy = d.NgayDangKy,
                 TrangThaiDangKy = d.TrangThai,
                 TrangThaiVe = d.Ve != null ? d.Ve.TrangThai : null,
                 ThoiGianCheckIn = d.Ve != null && d.Ve.CheckIn != null
                     ? d.Ve.CheckIn.ThoiGianCheckIn : (DateTime?)null,
                 HinhThuc = d.Ve != null && d.Ve.CheckIn != null
                     ? d.Ve.CheckIn.HinhThuc : null
             });

        public async Task<IActionResult> Index(int maSuKien, string? tuKhoa, string? trangThai, int trang = 1)
        {
            var sk = await LaySuKienCuaToi(maSuKien);
            if (sk == null) return NotFound();

            var q = Loc(maSuKien, tuKhoa, trangThai);
            var tongSoDong = await q.CountAsync();
            var tongTrang = Math.Max(1, (int)Math.Ceiling(tongSoDong / (double)KichThuocTrang));
            trang = Math.Clamp(trang, 1, tongTrang);

            var dong = await ChieuRaDong(q)
                .Skip((trang - 1) * KichThuocTrang)
                .Take(KichThuocTrang)
                .ToListAsync();

            var tatCa = _context.DangKies.Where(d => d.MaSuKien == maSuKien);
            var tongDangKy = await tatCa.CountAsync(d => d.TrangThai == "DaDangKy");
            var daCheckIn = await tatCa.CountAsync(d => d.TrangThai == "DaDangKy" && d.Ve != null && d.Ve.CheckIn != null);
            var daHuy = await tatCa.CountAsync(d => d.TrangThai == "DaHuy");

            return View(new DanhSachNguoiThamDuViewModel
            {
                SuKien = sk,
                Dong = dong,
                TuKhoa = tuKhoa,
                TrangThai = trangThai,
                Trang = trang,
                TongTrang = tongTrang,
                TongSoDong = tongSoDong,
                TongDangKy = tongDangKy,
                DaCheckIn = daCheckIn,
                ChuaCheckIn = tongDangKy - daCheckIn,
                DaHuy = daHuy
            });
        }

        public async Task<IActionResult> ChiTiet(int id)
        {
            var userId = _userManager.GetUserId(User);
            var laQuanTri = User.IsInRole("QuanTriVien");

            var dangKy = await _context.DangKies
                .Include(x => x.MaNguoiDungNavigation)
                .Include(x => x.MaSuKienNavigation)
                .Include(x => x.Ve).ThenInclude(v => v!.CheckIn)
                    .ThenInclude(c => c!.MaPhanCongNavigation)
                    .ThenInclude(p => p.MaNhanVienNavigation)
                .FirstOrDefaultAsync(x => x.MaDangKy == id
                    && (laQuanTri || x.MaSuKienNavigation.MaNguoiToChuc == userId));

            if (dangKy == null) return NotFound();
            return View(dangKy);
        }

        public async Task<IActionResult> XuatCsv(int maSuKien, string? tuKhoa, string? trangThai)
        {
            var sk = await LaySuKienCuaToi(maSuKien);
            if (sk == null) return NotFound();

            var dong = await ChieuRaDong(Loc(maSuKien, tuKhoa, trangThai)).ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Họ tên,Email,Số điện thoại,Ngày đăng ký,Trạng thái đăng ký,Trạng thái vé,Check-in lúc,Hình thức check-in");
            foreach (var r in dong)
            {
                sb.AppendLine(string.Join(",",
                    Csv(r.HoTen),
                    Csv(r.Email),
                    Csv(r.SoDienThoai),
                    Csv(ThoiGianHelper.Gio(r.NgayDangKy)),
                    Csv(ThoiGianHelper.NhanDangKy(r.TrangThaiDangKy)),
                    Csv(ThoiGianHelper.NhanVe(r.TrangThaiVe)),
                    Csv(ThoiGianHelper.Gio(r.ThoiGianCheckIn)),
                    Csv(ThoiGianHelper.NhanHinhThuc(r.HinhThuc))));
            }

            var utf8Bom = new UTF8Encoding(true);
            var bytes = utf8Bom.GetPreamble().Concat(utf8Bom.GetBytes(sb.ToString())).ToArray();
            var tenFile = $"nguoi-tham-du-{maSuKien}-{DateTime.Now:yyyyMMdd-HHmm}.csv";
            return File(bytes, "text/csv; charset=utf-8", tenFile);
        }

        // Bọc dấu nháy kép; chặn công thức Excel (ô bắt đầu bằng = + - @).
        private static string Csv(string? s)
        {
            s ??= "";
            if (s.Length > 0 && "=+-@".Contains(s[0])) s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}