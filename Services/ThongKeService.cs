using EventHub.Models;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Services
{
    public interface IThongKeService
    {
        Task<ThongKeSuKienViewModel> TheoSuKienAsync(SuKien sk);
        Task<ThongKeTongQuanViewModel> TongQuanAsync();
    }

    public class ThongKeService : IThongKeService
    {
        private readonly EventHubContext _context;
        public ThongKeService(EventHubContext context) { _context = context; }

        private static DateTime GioMay(DateTime utc) =>
            DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();

        private static string NhanTrangThaiSuKien(string s) => s switch
        {
            "Nhap" => "Nháp",
            "DangMo" => "Đang mở",
            "DangDienRa" => "Đang diễn ra",
            "KetThuc" => "Kết thúc",
            "DaHuy" => "Đã hủy",
            _ => s
        };

        private static string NhanVaiTro(string s) => s switch
        {
            "QuanTriVien" => "Quản trị viên",
            "BanToChuc" => "Ban tổ chức",
            "NhanVienCheckIn" => "Nhân viên check-in",
            "NguoiThamDu" => "Người tham dự",
            _ => s
        };

        public async Task<ThongKeSuKienViewModel> TheoSuKienAsync(SuKien sk)
        {
            var maSuKien = sk.MaSuKien;
            var dangKy = _context.DangKies.Where(d => d.MaSuKien == maSuKien);
            var tongDangKy = await dangKy.CountAsync(d => d.TrangThai == "DaDangKy");
            var daHuy = await dangKy.CountAsync(d => d.TrangThai == "DaHuy");

            var checkIns = _context.CheckIns
                .Where(c => c.MaVeNavigation.MaDangKyNavigation.MaSuKien == maSuKien);
            var daCheckIn = await checkIns.CountAsync();
            var qr = await checkIns.CountAsync(c => c.HinhThuc == "QR");

            var theoNhanVien = await checkIns
                .GroupBy(c => c.MaPhanCongNavigation.MaNhanVienNavigation.HoTen)
                .Select(g => new DongDem { Ten = g.Key, SoLuong = g.Count() })
                .OrderByDescending(x => x.SoLuong)
                .ToListAsync();

            var theoGio = (await checkIns.Select(c => c.ThoiGianCheckIn).ToListAsync())
                .Select(GioMay)
                .GroupBy(t => new DateTime(t.Year, t.Month, t.Day, t.Hour, 0, 0))
                .OrderBy(g => g.Key)
                .ToList();

            return new ThongKeSuKienViewModel
            {
                SuKien = sk,
                TongDangKy = tongDangKy,
                DaCheckIn = daCheckIn,
                ChuaCheckIn = Math.Max(0, tongDangKy - daCheckIn),
                DaHuy = daHuy,
                CheckInQr = qr,
                CheckInThuCong = daCheckIn - qr,
                TyLeThamDu = tongDangKy == 0 ? 0 : Math.Min(100, daCheckIn * 100.0 / tongDangKy),
                TyLeLapDay = sk.SucChua == 0 ? 0 : Math.Min(100, tongDangKy * 100.0 / sk.SucChua),
                NhanGio = theoGio.Select(g => g.Key.ToString("HH:00 dd/MM")).ToList(),
                SoCheckInTheoGio = theoGio.Select(g => g.Count()).ToList(),
                TheoNhanVien = theoNhanVien
            };
        }

        public async Task<ThongKeTongQuanViewModel> TongQuanAsync()
        {
            var tongSuKien = await _context.SuKiens.CountAsync();
            var tongNguoiDung = await _context.NguoiDungs.CountAsync();
            var tongDangKy = await _context.DangKies.CountAsync(d => d.TrangThai == "DaDangKy");
            var tongCheckIn = await _context.CheckIns.CountAsync();

            var theoTrangThai = (await _context.SuKiens
                .GroupBy(s => s.TrangThai)
                .Select(g => new { Ten = g.Key, SoLuong = g.Count() })
                .ToListAsync())
                .Select(x => new DongDem { Ten = NhanTrangThaiSuKien(x.Ten), SoLuong = x.SoLuong })
                .ToList();

            var theoVaiTro = (await _context.NguoiDungs
                .GroupBy(n => n.MaVaiTroNavigation.TenVaiTro)
                .Select(g => new { Ten = g.Key, SoLuong = g.Count() })
                .ToListAsync())
                .Select(x => new DongDem { Ten = NhanVaiTro(x.Ten), SoLuong = x.SoLuong })
                .ToList();

            var top = await _context.SuKiens
                .Select(s => new DongSuKienThongKe
                {
                    TieuDe = s.TieuDe,
                    SoDangKy = s.DangKies.Count(d => d.TrangThai == "DaDangKy"),
                    SoCheckIn = s.DangKies.Count(d => d.TrangThai == "DaDangKy"
                                                   && d.Ve != null && d.Ve.CheckIn != null)
                })
                .OrderByDescending(x => x.SoDangKy)
                .Take(5)
                .ToListAsync();

            var homNay = DateTime.Now.Date;
            var tuNgay = homNay.AddDays(-13);
            var ngayDangKy = (await _context.DangKies
                    .Where(d => d.NgayDangKy >= tuNgay.ToUniversalTime().AddDays(-1))
                    .Select(d => d.NgayDangKy)
                    .ToListAsync())
                .Select(t => GioMay(t).Date)
                .GroupBy(d => d)
                .ToDictionary(g => g.Key, g => g.Count());

            var nhanNgay = new List<string>();
            var soTheoNgay = new List<int>();
            for (var ngay = tuNgay; ngay <= homNay; ngay = ngay.AddDays(1))
            {
                nhanNgay.Add(ngay.ToString("dd/MM"));
                soTheoNgay.Add(ngayDangKy.TryGetValue(ngay, out var n) ? n : 0);
            }

            return new ThongKeTongQuanViewModel
            {
                TongSuKien = tongSuKien,
                TongNguoiDung = tongNguoiDung,
                TongDangKy = tongDangKy,
                TongCheckIn = tongCheckIn,
                TyLeThamDu = tongDangKy == 0 ? 0 : Math.Min(100, tongCheckIn * 100.0 / tongDangKy),
                SuKienTheoTrangThai = theoTrangThai,
                NguoiDungTheoVaiTro = theoVaiTro,
                TopSuKien = top,
                NhanNgay = nhanNgay,
                SoDangKyTheoNgay = soTheoNgay
            };
        }
    }
}