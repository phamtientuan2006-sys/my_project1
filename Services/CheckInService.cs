using EventHub.Models;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Services
{
    public record KetQuaCheckIn(bool ThanhCong, string ThongBao, string? HoTen = null);

    public interface ICheckInService
    {
        Task<KetQuaCheckIn> XacNhanAsync(int maSuKien, string maNhanVien, string? soVe,
            string? hinhThuc, string? lyDo, DateTime bayGio);
    }

    public class CheckInService : ICheckInService
    {
        private readonly EventHubContext _context;
        public CheckInService(EventHubContext context) { _context = context; }

        public async Task<KetQuaCheckIn> XacNhanAsync(int maSuKien, string maNhanVien, string? soVe,
            string? hinhThuc, string? lyDo, DateTime bayGio)
        {
            var ma = (soVe ?? "").Trim();
            var ht = hinhThuc == "ThuCong" ? "ThuCong" : "QR";
            var ly = (lyDo ?? "").Trim();

            if (ma.Length == 0) return new(false, "Chưa có mã vé.");
            if (ht == "ThuCong" && ly.Length < 3)
                return new(false, "Check-in thủ công cần nhập lý do (ít nhất 3 ký tự).");

            // 1. Nhân viên phải được phân công cho sự kiện này.
            var phanCong = await _context.PhanCongCheckIns
                .FirstOrDefaultAsync(p => p.MaSuKien == maSuKien && p.MaNhanVien == maNhanVien);
            if (phanCong == null)
                return new(false, "Bạn chưa được phân công check-in cho sự kiện này.");

            // 2. Tìm vé (kèm người tham dự, sự kiện, lượt check-in nếu có).
            var ve = ma.Length > 100 ? null : await _context.Ves
                .Include(v => v.CheckIn)
                .Include(v => v.MaDangKyNavigation).ThenInclude(d => d.MaNguoiDungNavigation)
                .Include(v => v.MaDangKyNavigation).ThenInclude(d => d.MaSuKienNavigation)
                .FirstOrDefaultAsync(v => v.SoVe == ma);
            if (ve == null) return new(false, "Vé không tồn tại.");

            var dangKy = ve.MaDangKyNavigation;
            var hoTen = dangKy.MaNguoiDungNavigation.HoTen;

            // 3. Đúng sự kiện, chưa bị hủy, sự kiện đang cho phép check-in.
            if (dangKy.MaSuKien != maSuKien)
                return new(false, "Vé này thuộc sự kiện khác.", hoTen);
            if (dangKy.TrangThai != "DaDangKy" || ve.TrangThai == "DaHuy")
                return new(false, "Vé đã bị hủy.", hoTen);

            var loiSuKien = dangKy.MaSuKienNavigation.KiemTraCheckIn(bayGio);
            if (loiSuKien != null) return new(false, loiSuKien, hoTen);

            // 4. Chưa check-in lần nào.
            if (ve.TrangThai == "DaSuDung" || ve.CheckIn != null)
            {
                var luc = ve.CheckIn == null ? "" :
                    " lúc " + DateTime.SpecifyKind(ve.CheckIn.ThoiGianCheckIn, DateTimeKind.Utc)
                                      .ToLocalTime().ToString("HH:mm dd/MM/yyyy");
                return new(false, "Vé đã được check-in" + luc + ".", hoTen);
            }

            // 5. Ghi nhận.
            _context.CheckIns.Add(new CheckIn
            {
                MaVe = ve.MaVe,
                MaPhanCong = phanCong.MaPhanCong,
                ThoiGianCheckIn = DateTime.UtcNow,
                HinhThuc = ht,
                GhiChu = ht == "ThuCong" ? (ly.Length > 300 ? ly[..300] : ly) : null
            });
            ve.TrangThai = "DaSuDung";

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return new(false, "Vé này vừa được check-in ở thiết bị khác.", hoTen);
            }

            return new(true, "Check-in thành công!", hoTen);
        }
    }
}