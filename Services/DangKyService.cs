using EventHub.Models;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Services
{
    public record KetQuaDangKy(bool ThanhCong, string ThongBao, int? MaDangKy = null,
        bool DaCoDangKy = false, bool KhongTimThay = false);

    public interface IDangKyService
    {
        Task<KetQuaDangKy> TaoAsync(int maSuKien, string maNguoiDung, DateTime bayGio);
    }

    public class DangKyService : IDangKyService
    {
        private readonly EventHubContext _context;
        public DangKyService(EventHubContext context) { _context = context; }

        public async Task<KetQuaDangKy> TaoAsync(int maSuKien, string maNguoiDung, DateTime bayGio)
        {
            await using var tx = await _context.Database.BeginTransactionAsync();

            // Khóa dòng sự kiện: hai người đăng ký cùng lúc sẽ được xử lý lần lượt.
            var sk = (await _context.SuKiens
                .FromSqlInterpolated($"SELECT * FROM dbo.SuKien WITH (UPDLOCK, ROWLOCK) WHERE MaSuKien = {maSuKien}")
                .ToListAsync()).FirstOrDefault();
            if (sk == null) return new(false, "Không tìm thấy sự kiện.", KhongTimThay: true);

            var lyDo = sk.KiemTraNhanDangKy(bayGio);
            if (lyDo != null) return new(false, lyDo);

            var dangKy = await _context.DangKies.Include(d => d.Ve)
                .FirstOrDefaultAsync(d => d.MaNguoiDung == maNguoiDung && d.MaSuKien == maSuKien);

            if (dangKy != null && dangKy.TrangThai == "DaDangKy")
                return new(true, "Bạn đã đăng ký sự kiện này. Đây là vé của bạn.", dangKy.MaDangKy, DaCoDangKy: true);

            var daDangKy = await _context.DangKies
                .CountAsync(d => d.MaSuKien == maSuKien && d.TrangThai == "DaDangKy");
            if (daDangKy >= sk.SucChua) return new(false, "Sự kiện đã hết chỗ.");

            if (dangKy == null)
            {
                dangKy = new DangKy
                {
                    MaNguoiDung = maNguoiDung,
                    MaSuKien = maSuKien,
                    TrangThai = "DaDangKy",
                    NgayDangKy = DateTime.UtcNow
                };
                _context.DangKies.Add(dangKy);
            }
            else
            {
                dangKy.TrangThai = "DaDangKy";
                dangKy.NgayDangKy = DateTime.UtcNow;
                dangKy.NgayHuy = null;
            }

            var soVe = Guid.NewGuid().ToString("N");
            if (dangKy.Ve == null)
                dangKy.Ve = new Ve { SoVe = soVe, TrangThai = "HopLe", NgayPhatHanh = DateTime.UtcNow };
            else
            {
                dangKy.Ve.SoVe = soVe;
                dangKy.Ve.TrangThai = "HopLe";
                dangKy.Ve.NgayPhatHanh = DateTime.UtcNow;
            }

            try
            {
                await _context.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch (DbUpdateException ex)
            {
                return new(false, "Lỗi CSDL: " + (ex.InnerException?.Message ?? ex.Message));
            }

            return new(true, "Đăng ký thành công! Vé của bạn đã được tạo.", dangKy.MaDangKy);
        }
    }
}