namespace EventHub.Models
{
    public static class LuuAnh
    {
        public const long ToiDa = 2 * 1024 * 1024;   // 2 MB

        // Lưu ảnh upload. Trả về (đường dẫn, null) nếu thành công hoặc (null, thông báo lỗi).
        public static async Task<(string? DuongDan, string? Loi)> LuuAsync(IFormFile file, string webRoot, string thuMuc)
        {
            if (file.Length == 0) return (null, "Tệp ảnh rỗng.");
            if (file.Length > ToiDa) return (null, "Ảnh tối đa 2 MB.");

            // Đọc 12 byte đầu để nhận dạng loại ảnh thật (không tin tên tệp hay Content-Type do trình duyệt gửi).
            var dau = new byte[12];
            int doc;
            await using (var s = file.OpenReadStream())
            {
                doc = await s.ReadAtLeastAsync(dau, 12, throwOnEndOfStream: false);
            }

            string? duoi = null;
            if (doc >= 3 && dau[0] == 0xFF && dau[1] == 0xD8 && dau[2] == 0xFF) duoi = ".jpg";
            else if (doc >= 8 && dau[0] == 0x89 && dau[1] == 0x50 && dau[2] == 0x4E && dau[3] == 0x47) duoi = ".png";
            else if (doc >= 12 && dau[0] == 'R' && dau[1] == 'I' && dau[2] == 'F' && dau[3] == 'F'
                     && dau[8] == 'W' && dau[9] == 'E' && dau[10] == 'B' && dau[11] == 'P') duoi = ".webp";
            if (duoi == null) return (null, "Chỉ chấp nhận ảnh JPG, PNG hoặc WebP.");

            var thuMucDich = Path.Combine(webRoot, "uploads", thuMuc);
            Directory.CreateDirectory(thuMucDich);

            var tenTep = Guid.NewGuid().ToString("N") + duoi;   // tên do máy chủ tự đặt
            await using (var fs = new FileStream(Path.Combine(thuMucDich, tenTep), FileMode.Create))
            {
                await file.CopyToAsync(fs);
            }
            return ($"/uploads/{thuMuc}/{tenTep}", null);
        }

        // Xóa ảnh đã upload; chỉ xóa các tệp nằm trong wwwroot/uploads.
        public static void Xoa(string? duongDan, string webRoot)
        {
            if (string.IsNullOrEmpty(duongDan) || !duongDan.StartsWith("/uploads/")) return;

            var goc = Path.GetFullPath(Path.Combine(webRoot, "uploads")) + Path.DirectorySeparatorChar;
            var tep = Path.GetFullPath(Path.Combine(webRoot, duongDan.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
            if (!tep.StartsWith(goc, StringComparison.OrdinalIgnoreCase)) return;   // chặn đường dẫn thoát khỏi thư mục uploads

            try { if (File.Exists(tep)) File.Delete(tep); } catch { /* bỏ qua lỗi xóa tệp */ }
        }
    }
}