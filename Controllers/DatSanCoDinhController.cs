using DatSanBanh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace DatSanBanh.Controllers
{
    public class DatSanCoDinhController : Controller
    {
        QuanLyDatSanBanhContext db = new QuanLyDatSanBanhContext();

        private NguoiDung? LayNguoiDungHienTai()
        {
            var session = HttpContext.Session.GetString("NguoiDung");
            if (string.IsNullOrEmpty(session)) return null;

            var ndSession = JsonConvert.DeserializeObject<NguoiDung>(session);
            if (ndSession == null) return null;

            if (ndSession.MaNguoiDung > 0)
            {
                var theoId = db.NguoiDungs.AsNoTracking()
                    .FirstOrDefault(x => x.MaNguoiDung == ndSession.MaNguoiDung);
                if (theoId != null) return theoId;
            }

            if (!string.IsNullOrWhiteSpace(ndSession.Email))
            {
                var theoEmail = db.NguoiDungs.AsNoTracking()
                    .FirstOrDefault(x => x.Email == ndSession.Email);
                if (theoEmail != null) return theoEmail;
            }

            if (!string.IsNullOrWhiteSpace(ndSession.HoTen))
            {
                var theoTen = db.NguoiDungs.AsNoTracking()
                    .FirstOrDefault(x => x.HoTen == ndSession.HoTen);
                if (theoTen != null) return theoTen;
            }

            return ndSession;
        }

        private NguoiDung DamBaoNguoiDungTrongDb(NguoiDung nd)
        {
            var userDb = db.NguoiDungs
                .FirstOrDefault(u => (nd.MaNguoiDung > 0 && u.MaNguoiDung == nd.MaNguoiDung)
                                  || (!string.IsNullOrWhiteSpace(nd.Email) && u.Email == nd.Email)
                                  || (!string.IsNullOrWhiteSpace(nd.HoTen) && u.HoTen == nd.HoTen));

            if (userDb != null) return userDb;

            var taoMoi = new NguoiDung
            {
                HoTen = string.IsNullOrWhiteSpace(nd.HoTen) ? "Khách hàng" : nd.HoTen,
                Email = string.IsNullOrWhiteSpace(nd.Email) ? $"user_{Guid.NewGuid():N}@local.vn" : nd.Email,
                SoDienThoai = nd.SoDienThoai,
                MatKhau = "123456",
                VaiTro = "KhachHang",
                TrangThaiHoatDong = true,
                NgayTao = DateTime.Now
            };
            db.NguoiDungs.Add(taoMoi);
            db.SaveChanges();
            return taoMoi;
        }

        private void NapDuLieuForm()
        {
            ViewBag.DanhSachSan = db.SanBongs.Where(s => s.TrangThai == "HoatDong").ToList();
            ViewBag.BangGia = db.BangGias.ToList();
        }

        public IActionResult Index()
        {
            return RedirectToAction("LichSu", "DatSan", new { loai = "codinh" });
        }

        [HttpGet]
        public IActionResult LichSu()
        {
            return RedirectToAction("LichSu", "DatSan", new { loai = "codinh" });
        }

        [HttpGet]
        public IActionResult DatLich(int? maSan)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            NapDuLieuForm();

            var model = new DatSanCoDinh
            {
                MaSan = maSan ?? 0,
                NgayBatDau = DateTime.Today.AddDays(1),
                NgayKetThuc = DateTime.Today.AddMonths(1),
                GioBatDau = new TimeSpan(18, 0, 0),
                GioKetThuc = new TimeSpan(19, 0, 0)
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> DatLich(DatSanCoDinh model, int[] thu, string? ghiChu)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            if (!model.NgayBatDau.HasValue || !model.NgayKetThuc.HasValue)
            {
                ViewBag.Loi = "Vui lòng chọn đầy đủ ngày bắt đầu và ngày kết thúc.";
                NapDuLieuForm();
                return View(model);
            }

            if (model.NgayKetThuc.Value.Date <= model.NgayBatDau.Value.Date)
            {
                ViewBag.Loi = "Ngày kết thúc phải lớn hơn ngày bắt đầu.";
                NapDuLieuForm();
                return View(model);
            }

            if (!model.GioBatDau.HasValue || !model.GioKetThuc.HasValue || model.GioKetThuc <= model.GioBatDau)
            {
                ViewBag.Loi = "Giờ kết thúc phải lớn hơn giờ bắt đầu.";
                NapDuLieuForm();
                return View(model);
            }

            if (thu == null || thu.Length == 0)
            {
                ViewBag.Loi = "Vui lòng chọn ít nhất một thứ trong tuần.";
                NapDuLieuForm();
                return View(model);
            }

            var san = await db.SanBongs.FindAsync(model.MaSan);
            if (san == null)
            {
                ViewBag.Loi = "Sân bóng không tồn tại.";
                NapDuLieuForm();
                return View(model);
            }

            var nguoiDungDb = DamBaoNguoiDungTrongDb(nd);

            var ngayBd = model.NgayBatDau.Value.Date;
            var ngayKt = model.NgayKetThuc.Value.Date;
            var gioBd = model.GioBatDau.Value;
            var gioKt = model.GioKetThuc.Value;

            var cacNgayDa = new List<DateTime>();
            for (var ngay = ngayBd; ngay <= ngayKt; ngay = ngay.AddDays(1))
            {
                if (thu.Contains((int)ngay.DayOfWeek))
                    cacNgayDa.Add(ngay);
            }

            if (!cacNgayDa.Any())
            {
                ViewBag.Loi = "Không có ngày nào trong khoảng thời gian đã chọn khớp với các thứ bạn tick.";
                NapDuLieuForm();
                return View(model);
            }

            var ngayBiTrung = await db.DatSans
                .Where(d => d.MaSan == model.MaSan
                         && d.TrangThai != "DaHuy"
                         && d.NgayDat.HasValue
                         && cacNgayDa.Contains(d.NgayDat.Value.Date)
                         && d.GioBatDau < gioKt
                         && d.GioKetThuc > gioBd)
                .Select(d => d.NgayDat!.Value.Date)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();

            if (ngayBiTrung.Any())
            {
                ViewBag.Loi = "Trùng lịch ở các ngày: " + string.Join(", ", ngayBiTrung.Select(x => x.ToString("dd/MM/yyyy")));
                NapDuLieuForm();
                return View(model);
            }

            double soGio = (gioKt - gioBd).TotalHours;
            decimal tongTienGoc = 0;

            foreach (var ngay in cacNgayDa)
            {
                bool laCuoiTuan = ngay.DayOfWeek == DayOfWeek.Saturday || ngay.DayOfWeek == DayOfWeek.Sunday;
                var bg = await db.BangGias.FirstOrDefaultAsync(g => g.LoaiSan == san.LoaiSan
                                                                  && g.LaCuoiTuan == laCuoiTuan
                                                                  && g.GioBatDau <= gioBd
                                                                  && g.GioKetThuc >= gioBd)
                      ?? await db.BangGias.FirstOrDefaultAsync(g => g.LoaiSan == san.LoaiSan && g.LaCuoiTuan == laCuoiTuan);

                decimal giaGio = bg?.GiaMoiGio ?? (san.LoaiSan == 7 ? 500000m : 250000m);
                tongTienGoc += giaGio * (decimal)soGio;
            }

            int tongBuoi = cacNgayDa.Count;
            int phanTramGiam = tongBuoi >= 12 ? 15 : (tongBuoi >= 8 ? 10 : (tongBuoi >= 4 ? 5 : 0));
            decimal tongTienChung = Math.Round(tongTienGoc * (100 - phanTramGiam) / 100m, 0);

            var tenThu = new Dictionary<int, string>
            {
                { 1, "T2" }, { 2, "T3" }, { 3, "T4" }, { 4, "T5" }, { 5, "T6" }, { 6, "T7" }, { 0, "CN" }
            };

            model.MaDatSanCoDinh = 0;
            model.MaNguoiDung = nguoiDungDb.MaNguoiDung;
            model.NgayBatDau = ngayBd;
            model.NgayKetThuc = ngayKt;
            model.CacThuTrongTuan = string.Join(", ", thu.OrderBy(t => t == 0 ? 7 : t).Select(t => tenThu[t]));
            model.TongSoBuoi = tongBuoi;
            model.PhanTramGiam = phanTramGiam;
            model.TongTien = tongTienChung;
            model.TienCoc = 0;
            model.TrangThai = "ChoThanhToan";
            model.NgayTao = DateTime.Now;

            using var tran = await db.Database.BeginTransactionAsync();
            try
            {
                db.DatSanCoDinhs.Add(model);
                await db.SaveChangesAsync();

                foreach (var ngay in cacNgayDa)
                {
                    db.DatSans.Add(new DatSan
                    {
                        MaNguoiDung = nguoiDungDb.MaNguoiDung,
                        MaSan = model.MaSan,
                        MaDatSanCoDinh = model.MaDatSanCoDinh,
                        NgayDat = ngay,
                        GioBatDau = gioBd,
                        GioKetThuc = gioKt,
                        GiaSan = 0,
                        TienGiam = 0,
                        TongTien = 0,
                        TienCoc = 0,
                        TrangThai = "ChoThanhToan",
                        GhiChu = string.IsNullOrWhiteSpace(ghiChu)
                            ? $"[Gói cố định #{model.MaDatSanCoDinh}]"
                            : $"[Gói cố định #{model.MaDatSanCoDinh}] {ghiChu.Trim()}",
                        NgayTao = DateTime.Now
                    });
                }

                await db.SaveChangesAsync();
                await tran.CommitAsync();

                TempData["Success"] = $"Đã tạo gói cố định #{model.MaDatSanCoDinh} ({tongBuoi} buổi) — Tổng tiền chung: {tongTienChung:N0}đ. Vui lòng gửi hình minh chứng thanh toán để Admin duyệt.";
                return RedirectToAction("ChiTiet", new { id = model.MaDatSanCoDinh });
            }
            catch (Exception ex)
            {
                await tran.RollbackAsync();
                ViewBag.Loi = "Không thể lưu phiếu đặt sân cố định: " + (ex.InnerException?.Message ?? ex.Message);
                NapDuLieuForm();
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult ChiTiet(int id)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var nguoiDungDb = db.NguoiDungs.AsNoTracking()
                .FirstOrDefault(u => (nd.MaNguoiDung > 0 && u.MaNguoiDung == nd.MaNguoiDung)
                                  || (!string.IsNullOrWhiteSpace(nd.Email) && u.Email == nd.Email)
                                  || (!string.IsNullOrWhiteSpace(nd.HoTen) && u.HoTen == nd.HoTen));
            int maNd = nguoiDungDb?.MaNguoiDung ?? nd.MaNguoiDung;

            var phieu = db.DatSanCoDinhs
                .Include(p => p.MaSanNavigation)
                .Include(p => p.DatSans)
                .FirstOrDefault(p => p.MaDatSanCoDinh == id && p.MaNguoiDung == maNd);

            if (phieu == null)
                return NotFound();

            phieu.DatSans = phieu.DatSans.OrderBy(d => d.NgayDat).ToList();

            ViewBag.DanhSachThanhToan = db.ThanhToans
                .Where(t => t.MaDatSanCoDinh == phieu.MaDatSanCoDinh)
                .OrderByDescending(t => t.ThoiGianThanhToan)
                .ToList();

            return View(phieu);
        }

        [HttpGet]
        public IActionResult KiemTraTrangThaiThanhToan(int id)
        {
            var phieu = db.DatSanCoDinhs.AsNoTracking().FirstOrDefault(p => p.MaDatSanCoDinh == id);
            if (phieu == null)
            {
                return NotFound(new { daThanhToan = false, trangThai = "KhongTimThay" });
            }

            bool daThanhToan = phieu.TrangThai == "HoanThanh"
                               || db.ThanhToans.AsNoTracking().Any(t =>
                                   t.MaDatSanCoDinh == phieu.MaDatSanCoDinh &&
                                   t.TrangThai == "ThanhCong" &&
                                   t.SoTien >= phieu.TongTien);

            return Json(new
            {
                daThanhToan,
                daHuy = phieu.TrangThai == "DaHuy",
                trangThai = phieu.TrangThai
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XacNhanThanhToan100(int id, IFormFile? hinhAnhMinhChung)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var nguoiDungDb = DamBaoNguoiDungTrongDb(nd);

            var phieu = await db.DatSanCoDinhs
                .Include(p => p.DatSans)
                .FirstOrDefaultAsync(p => p.MaDatSanCoDinh == id && p.MaNguoiDung == nguoiDungDb.MaNguoiDung);

            if (phieu == null)
                return NotFound();

            if (phieu.TrangThai == "DaHuy")
            {
                TempData["Error"] = "Gói cố định đã hủy, không thể gửi minh chứng thanh toán.";
                return RedirectToAction("ChiTiet", new { id = phieu.MaDatSanCoDinh });
            }

            if (hinhAnhMinhChung == null || hinhAnhMinhChung.Length == 0)
            {
                TempData["Error"] = "Vui lòng tải lên hình ảnh minh chứng chuyển khoản trước khi gửi!";
                return RedirectToAction("ChiTiet", new { id = phieu.MaDatSanCoDinh });
            }

            string ext = Path.GetExtension(hinhAnhMinhChung.FileName).ToLowerInvariant();
            string[] allowedExt = { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowedExt.Contains(ext))
            {
                TempData["Error"] = "Chỉ chấp nhận ảnh minh chứng định dạng .jpg, .jpeg, .png hoặc .webp.";
                return RedirectToAction("ChiTiet", new { id = phieu.MaDatSanCoDinh });
            }

            if (hinhAnhMinhChung.Length > 5 * 1024 * 1024)
            {
                TempData["Error"] = "Dung lượng ảnh minh chứng tối đa là 5MB.";
                return RedirectToAction("ChiTiet", new { id = phieu.MaDatSanCoDinh });
            }

            string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "minhchung");
            Directory.CreateDirectory(folderPath);

            string fileName = $"codinh_{phieu.MaDatSanCoDinh}_{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}{ext}";
            string fullPath = Path.Combine(folderPath, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await hinhAnhMinhChung.CopyToAsync(stream);
            }

            string duongDanAnh = $"/uploads/minhchung/{fileName}";
            decimal soTienThanhToan = phieu.TongTien;

            bool daThanhToanThanhCong = phieu.TrangThai == "HoanThanh"
                || await db.ThanhToans.AsNoTracking().AnyAsync(t =>
                    t.MaDatSanCoDinh == phieu.MaDatSanCoDinh &&
                    t.TrangThai == "ThanhCong" &&
                    t.SoTien >= soTienThanhToan);

            if (daThanhToanThanhCong)
            {
                var ttThanhCong = await db.ThanhToans
                    .Where(t => t.MaDatSanCoDinh == phieu.MaDatSanCoDinh && t.TrangThai == "ThanhCong")
                    .OrderByDescending(t => t.ThoiGianThanhToan)
                    .FirstOrDefaultAsync();

                if (ttThanhCong != null)
                {
                    ttThanhCong.HinhAnhMinhChung = duongDanAnh;
                }
                else
                {
                    db.ThanhToans.Add(new ThanhToan
                    {
                        MaDatSan = null,
                        MaDatSanCoDinh = phieu.MaDatSanCoDinh,
                        SoTien = soTienThanhToan,
                        PhuongThuc = "VietQR",
                        LoaiThanhToan = "TienCoc",
                        TrangThai = "ThanhCong",
                        ThoiGianThanhToan = DateTime.Now,
                        HinhAnhMinhChung = duongDanAnh
                    });
                }

                phieu.TrangThai = "HoanThanh";
                await db.SaveChangesAsync();
                TempData["Success"] = $"Đã đính kèm hình minh chứng thanh toán thành công cho gói cố định #{phieu.MaDatSanCoDinh}.";
                return RedirectToAction("ChiTiet", new { id = phieu.MaDatSanCoDinh });
            }

            phieu.TienCoc = 0;
            phieu.TrangThai = "ChoDuyet";

            var ttCoDinh = await db.ThanhToans.FirstOrDefaultAsync(t =>
                t.MaDatSanCoDinh == phieu.MaDatSanCoDinh);

            if (ttCoDinh == null)
            {
                db.ThanhToans.Add(new ThanhToan
                {
                    MaDatSan = null,
                    MaDatSanCoDinh = phieu.MaDatSanCoDinh,
                    SoTien = soTienThanhToan,
                    PhuongThuc = "VietQR",
                    LoaiThanhToan = "TienCoc",
                    TrangThai = "ChoDuyet",
                    ThoiGianThanhToan = DateTime.Now,
                    HinhAnhMinhChung = duongDanAnh
                });
            }
            else
            {
                ttCoDinh.SoTien = soTienThanhToan;
                ttCoDinh.PhuongThuc = "VietQR";
                ttCoDinh.LoaiThanhToan = "TienCoc";
                ttCoDinh.HinhAnhMinhChung = duongDanAnh;
                ttCoDinh.ThoiGianThanhToan = DateTime.Now;
                if (ttCoDinh.TrangThai != "ThanhCong")
                {
                    ttCoDinh.TrangThai = "ChoDuyet";
                }
            }

            foreach (var buoi in phieu.DatSans)
            {
                if (buoi.TrangThai != "DaHuy" && buoi.TrangThai != "DaCoc")
                {
                    buoi.TrangThai = "ChoThanhToan";
                }
            }

            await db.SaveChangesAsync();
            TempData["Success"] = $"Đã gửi hình minh chứng thanh toán ({soTienThanhToan:N0}đ) cho gói cố định #{phieu.MaDatSanCoDinh}. Vui lòng chờ Admin duyệt.";
            return RedirectToAction("ChiTiet", new { id = phieu.MaDatSanCoDinh });
        }

        [HttpPost]
        public IActionResult HuyPhieu(int id)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var nguoiDungDb = db.NguoiDungs.AsNoTracking()
                .FirstOrDefault(u => (nd.MaNguoiDung > 0 && u.MaNguoiDung == nd.MaNguoiDung)
                                  || (!string.IsNullOrWhiteSpace(nd.Email) && u.Email == nd.Email)
                                  || (!string.IsNullOrWhiteSpace(nd.HoTen) && u.HoTen == nd.HoTen));
            int maNd = nguoiDungDb?.MaNguoiDung ?? nd.MaNguoiDung;

            var phieu = db.DatSanCoDinhs
                .Include(p => p.DatSans)
                .FirstOrDefault(p => p.MaDatSanCoDinh == id && p.MaNguoiDung == maNd);

            if (phieu != null && phieu.TrangThai != "DaHuy")
            {
                phieu.TrangThai = "DaHuy";
                foreach (var buoi in phieu.DatSans)
                {
                    buoi.TrangThai = "DaHuy";
                }
                db.SaveChanges();
                TempData["Success"] = $"Đã hủy gói cố định #{phieu.MaDatSanCoDinh}.";
            }

            return RedirectToAction("LichSu", "DatSan", new { loai = "codinh" });
        }
    }
}