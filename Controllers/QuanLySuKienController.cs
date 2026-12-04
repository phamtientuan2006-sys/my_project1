using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;   // SelectList: dữ liệu cho ô chọn (dropdown)
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;


namespace EventHub.Controllers
{
    // Chỉ ban tổ chức và quản trị viên được vào.
    [Authorize(Roles = "BanToChuc,QuanTriVien")]
    public class QuanLySuKienController : Controller
    {
        private readonly EventHubContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IWebHostEnvironment _env;
        public QuanLySuKienController(EventHubContext context, UserManager<IdentityUser> userManager, IWebHostEnvironment env)
        {
            _db = context;
            _userManager = userManager;
            _env = env;
        }

        // Người đang đăng nhập có phải quản trị viên không?
        private bool LaQuanTri => User.IsInRole("QuanTriVien");

        // Lấy sự kiện theo mã, CHỈ khi người này có quyền (là chủ sự kiện hoặc là quản trị viên).
        // Trả về null nếu không tồn tại hoặc không có quyền, nên người ngoài không sửa được sự kiện của người khác.
        private async Task<SuKien?> LaySuKienCuaToi(int id)
        {
            var userId = _userManager.GetUserId(User);
            var laQuanTri = LaQuanTri;   // gán ra biến cục bộ để dùng trong câu truy vấn
            return await _db.SuKiens.FirstOrDefaultAsync(
                s => s.MaSuKien == id && (laQuanTri || s.MaNguoiToChuc == userId));
        }

        // Nạp danh sách chủ đề cho ô chọn; "chon" là chủ đề đang được chọn sẵn.
        private async Task NapChuDe(int? chon = null)
        {
            var ds = await _db.ChuDes.OrderBy(c => c.TenChuDe).ToListAsync();
            ViewBag.ChuDe = new SelectList(ds, "MaChuDe", "TenChuDe", chon);
        }

        // ===== DANH SÁCH =====
        private const int KichThuocTrang = 10;

        public async Task<IActionResult> Index(string? tuKhoa, string? trangThai, int? maChuDe, int trang = 1)
        {
            var userId = _userManager.GetUserId(User);

            var query = _db.SuKiens.AsQueryable();
            if (!LaQuanTri)                                           // ban tổ chức chỉ thấy sự kiện của mình
                query = query.Where(s => s.MaNguoiToChuc == userId);

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                var k = tuKhoa.Trim();
                query = query.Where(s => s.TieuDe.Contains(k) || (s.DiaDiem != null && s.DiaDiem.Contains(k)));
            }
            if (!string.IsNullOrEmpty(trangThai))
                query = query.Where(s => s.TrangThai == trangThai);
            if (maChuDe.HasValue && maChuDe.Value > 0)
                query = query.Where(s => s.MaChuDe == maChuDe.Value);

            var tongSoDong = await query.CountAsync();
            var tongTrang = Math.Max(1, (int)Math.Ceiling(tongSoDong / (double)KichThuocTrang));
            trang = Math.Clamp(trang, 1, tongTrang);

            var dong = await query
                .OrderByDescending(s => s.ThoiGianBatDau)
                .Skip((trang - 1) * KichThuocTrang)
                .Take(KichThuocTrang)
                .Select(s => new SuKienDongViewModel
                {
                    MaSuKien = s.MaSuKien,
                    TieuDe = s.TieuDe,
                    TenChuDe = s.MaChuDeNavigation.TenChuDe,
                    TenNguoiToChuc = s.MaNguoiToChucNavigation.HoTen,
                    ThoiGianBatDau = s.ThoiGianBatDau,
                    SucChua = s.SucChua,
                    TrangThai = s.TrangThai,
                    TrangThaiDuyet = s.TrangThaiDuyet,
                    SoDangKy = s.DangKies.Count(d => d.TrangThai == "DaDangKy"),
                    SoCheckIn = s.DangKies.Count(d => d.TrangThai == "DaDangKy"
                                                   && d.Ve != null && d.Ve.CheckIn != null)
                })
                .ToListAsync();

            return View(new DanhSachSuKienQuanLyViewModel
            {
                Dong = dong,
                DsChuDe = await _db.ChuDes.OrderBy(c => c.TenChuDe).ToListAsync(),
                TuKhoa = tuKhoa,
                TrangThai = trangThai,
                MaChuDe = maChuDe,
                Trang = trang,
                TongTrang = tongTrang,
                TongSoDong = tongSoDong,
                LaQuanTri = LaQuanTri
            });
        }

        // ===== TẠO MỚI =====
        public async Task<IActionResult> Create()      // GET: hiện form trống
        {
            await NapChuDe();
            return View(new SuKienFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        
        public async Task<IActionResult> Create(SuKienFormViewModel m)
        {
            string? anh = null;
            if (m.AnhBiaFile != null && m.AnhBiaFile.Length > 0)
            {
                var (dd, loi) = await LuuAnh.LuuAsync(m.AnhBiaFile, _env.WebRootPath, "su-kien");
                if (loi != null) ModelState.AddModelError(nameof(m.AnhBiaFile), loi);
                else anh = dd;
            }

            if (!ModelState.IsValid)
            {
                LuuAnh.Xoa(anh, _env.WebRootPath);      // dữ liệu sai thì bỏ ảnh vừa lưu
                await NapChuDe(m.MaChuDe);
                return View(m);
            }

            var sk = new SuKien
            {
                MaNguoiToChuc = _userManager.GetUserId(User)!,
                MaChuDe = m.MaChuDe,
                TieuDe = m.TieuDe.Trim(),
                MoTa = m.MoTa,
                DiaDiem = m.DiaDiem.Trim(),
                AnhBia = anh,
                ThoiGianBatDau = m.ThoiGianBatDau,
                ThoiGianKetThuc = m.ThoiGianKetThuc,
                SucChua = m.SucChua,
                HanDangKy = m.HanDangKy,
                ThoiGianMoCheckIn = m.ThoiGianMoCheckIn,
                ThoiGianDongCheckIn = m.ThoiGianDongCheckIn,
                TrangThai = "Nhap",
                TrangThaiDuyet = "DaDuyet",
                NgayTao = DateTime.UtcNow,
                NgayCapNhat = DateTime.UtcNow
            };

            _db.SuKiens.Add(sk);
            try { await _db.SaveChangesAsync(); }
            catch { LuuAnh.Xoa(anh, _env.WebRootPath); throw; }

            TempData["ThanhCong"] = "Đã tạo sự kiện ở trạng thái nháp. Bấm Công bố khi sẵn sàng mở đăng ký.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var sk = await LaySuKienCuaToi(id);
            if (sk == null) return NotFound();

            if (sk.TrangThai == "KetThuc" || sk.TrangThai == "DaHuy")
            {
                TempData["Loi"] = "Sự kiện đã kết thúc hoặc đã hủy nên không thể sửa.";
                return RedirectToAction(nameof(Index));
            }

            await NapChuDe(sk.MaChuDe);
            return View(new SuKienFormViewModel
            {
                MaSuKien = sk.MaSuKien,
                TieuDe = sk.TieuDe,
                MoTa = sk.MoTa,
                DiaDiem = sk.DiaDiem ?? "",
                MaChuDe = sk.MaChuDe,
                ThoiGianBatDau = sk.ThoiGianBatDau,
                ThoiGianKetThuc = sk.ThoiGianKetThuc,
                SucChua = sk.SucChua,
                HanDangKy = sk.HanDangKy,
                ThoiGianMoCheckIn = sk.ThoiGianMoCheckIn,
                ThoiGianDongCheckIn = sk.ThoiGianDongCheckIn,
                AnhBiaHienTai = sk.AnhBia
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SuKienFormViewModel m)
        {
            var sk = await LaySuKienCuaToi(m.MaSuKien);
            if (sk == null) return NotFound();

            if (sk.TrangThai == "KetThuc" || sk.TrangThai == "DaHuy")
            {
                TempData["Loi"] = "Sự kiện đã kết thúc hoặc đã hủy nên không thể sửa.";
                return RedirectToAction(nameof(Index));
            }

            var soDangKy = await _db.DangKies
                .CountAsync(d => d.MaSuKien == sk.MaSuKien && d.TrangThai == "DaDangKy");
            if (m.SucChua < soDangKy)
                ModelState.AddModelError(nameof(m.SucChua),
                    $"Đã có {soDangKy} người đăng ký, sức chứa không được nhỏ hơn số này.");

            string? anhMoi = null;
            if (m.AnhBiaFile != null && m.AnhBiaFile.Length > 0)
            {
                var (dd, loi) = await LuuAnh.LuuAsync(m.AnhBiaFile, _env.WebRootPath, "su-kien");
                if (loi != null) ModelState.AddModelError(nameof(m.AnhBiaFile), loi);
                else anhMoi = dd;
            }

            if (!ModelState.IsValid)
            {
                LuuAnh.Xoa(anhMoi, _env.WebRootPath);
                m.AnhBiaHienTai = sk.AnhBia;
                await NapChuDe(m.MaChuDe);
                return View(m);
            }

            var anhCu = sk.AnhBia;

            sk.MaChuDe = m.MaChuDe;
            sk.TieuDe = m.TieuDe.Trim();
            sk.MoTa = m.MoTa;
            sk.DiaDiem = m.DiaDiem.Trim();
            sk.ThoiGianBatDau = m.ThoiGianBatDau;
            sk.ThoiGianKetThuc = m.ThoiGianKetThuc;
            sk.SucChua = m.SucChua;
            sk.HanDangKy = m.HanDangKy;
            sk.ThoiGianMoCheckIn = m.ThoiGianMoCheckIn;
            sk.ThoiGianDongCheckIn = m.ThoiGianDongCheckIn;
            sk.NgayCapNhat = DateTime.UtcNow;

            if (anhMoi != null) sk.AnhBia = anhMoi;          // có ảnh mới thì thay
            else if (m.XoaAnh) sk.AnhBia = null;             // hoặc người dùng chọn xóa ảnh

            try { await _db.SaveChangesAsync(); }
            catch { LuuAnh.Xoa(anhMoi, _env.WebRootPath); throw; }

            if (sk.AnhBia != anhCu) LuuAnh.Xoa(anhCu, _env.WebRootPath);   // lưu xong mới xóa ảnh cũ

            TempData["ThanhCong"] = "Đã lưu thay đổi.";
            return RedirectToAction(nameof(Index));
        }

        // ===== HỦY SỰ KIỆN =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Huy(int maSuKien)
        {
            var sk = await LaySuKienCuaToi(maSuKien);
            if (sk == null) return NotFound();

            if (sk.TrangThai == "KetThuc" || sk.TrangThai == "DaHuy")
            {
                TempData["Loi"] = "Sự kiện đã kết thúc hoặc đã được hủy trước đó.";
                return RedirectToAction(nameof(Index));
            }

            sk.TrangThai = "DaHuy";             // đóng đăng ký (action đăng ký chỉ nhận sự kiện "DangMo")
            sk.NgayCapNhat = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = "Đã hủy sự kiện.";
            return RedirectToAction(nameof(Index));
        }
        public async Task<IActionResult> ChiTiet(int id)
        {
            var sk = await LaySuKienCuaToi(id);        // kiểm tra quyền sở hữu như các action khác
            if (sk == null) return NotFound();

            // Các phiên của sự kiện, lấy kèm diễn giả (Include), xếp theo giờ bắt đầu.
            var phiens = await _db.PhienHoiThaos
                .Where(p => p.MaSuKien == id)
                .Include(p => p.MaDienGia)
                .OrderBy(p => p.ThoiGianBatDau)
                .ToListAsync();

            // Các nhân viên đã được phân công, lấy kèm thông tin người đó.
            var phanCongs = await _db.PhanCongCheckIns
                .Where(p => p.MaSuKien == id)
                .Include(p => p.MaNhanVienNavigation)
                .ToListAsync();

            // Mã của những người đã được phân công, để loại ra khỏi danh sách "có thể gán thêm".
            var daPhanCong = phanCongs.Select(p => p.MaNhanVien).ToList();

            // Nhân viên có thể gán thêm: đúng vai trò NhanVienCheckIn, chưa bị khóa, chưa được phân công.
            var nhanVien = await _db.NguoiDungs
                .Where(n => n.MaVaiTroNavigation.TenVaiTro == "NhanVienCheckIn"
                         && !n.BiKhoa
                         && !daPhanCong.Contains(n.MaNguoiDung))
                .OrderBy(n => n.HoTen)
                .ToListAsync();

            return View(new ChiTietSuKienViewModel
            {
                SuKien = sk,
                Phiens = phiens,
                PhanCongs = phanCongs,
                NhanVienChuaPhanCong = nhanVien
            });
        }
        // ===== CÔNG BỐ: nháp -> mở đăng ký =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CongBo(int maSuKien)
        {
            var sk = await LaySuKienCuaToi(maSuKien);
            if (sk == null) return NotFound();

            if (sk.TrangThaiDuyet == "BiKhoa")
            {
                TempData["Loi"] = "Sự kiện đang bị quản trị viên khóa nên không thể công bố.";
                return RedirectToAction(nameof(Index));
            }
            if (sk.TrangThai != "Nhap")
            {
                TempData["Loi"] = "Chỉ công bố được sự kiện đang ở trạng thái nháp.";
                return RedirectToAction(nameof(Index));
            }
            if (sk.ThoiGianKetThuc <= DateTime.Now)
            {
                TempData["Loi"] = "Sự kiện đã kết thúc nên không thể công bố.";
                return RedirectToAction(nameof(Index));
            }

            sk.TrangThai = "DangMo";               // từ giờ hiện công khai và nhận đăng ký
            sk.NgayCapNhat = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = "Đã công bố sự kiện.";
            return RedirectToAction(nameof(Index));
        }

        // ===== GỠ CÔNG BỐ (tạm dừng): mở đăng ký -> nháp =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GoCongBo(int maSuKien)
        {
            var sk = await LaySuKienCuaToi(maSuKien);
            if (sk == null) return NotFound();

            if (sk.TrangThai != "DangMo")
            {
                TempData["Loi"] = "Chỉ gỡ được sự kiện đang mở đăng ký.";
                return RedirectToAction(nameof(Index));
            }

            sk.TrangThai = "Nhap";                 // ẩn khỏi trang công khai; người đã đăng ký vẫn giữ vé
            sk.NgayCapNhat = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            TempData["ThanhCong"] = "Đã gỡ công bố sự kiện (tạm dừng).";
            return RedirectToAction(nameof(Index));
        }
    }
}