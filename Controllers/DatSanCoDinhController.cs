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
            return JsonConvert.DeserializeObject<NguoiDung>(session);
        }

        private void NapDuLieuForm()
        {
            ViewBag.DanhSachSan = db.SanBongs.Where(s => s.TrangThai == "HoatDong").ToList();
            ViewBag.BangGia = db.BangGias.ToList();
        }

        // GET: /DatSanCoDinh/Index -> Chuyển thẳng về tab cố định của trang Lịch sử
        public IActionResult Index()
        {
            return RedirectToAction("LichSu", "DatSan", new { loai = "codinh" });
        }

        // GET: /DatSanCoDinh/DatLich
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

        // POST: /DatSanCoDinh/DatLich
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
            var danhSachBuoiCoGia = new List<(DateTime Ngay, decimal GiaGio)>();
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
                danhSachBuoiCoGia.Add((ngay, giaGio));
                tongTienGoc += giaGio * (decimal)soGio;
            }

            int tongBuoi = danhSachBuoiCoGia.Count;
            int phanTramGiam = tongBuoi >= 12 ? 15 : (tongBuoi >= 8 ? 10 : (tongBuoi >= 4 ? 5 : 0));
            decimal tongTien = Math.Round(tongTienGoc * (100 - phanTramGiam) / 100m, 0);
            decimal tienCoc = Math.Round(tongTien * 0.3m, 0);

            var tenThu = new Dictionary<int, string>
            {
                { 1, "T2" }, { 2, "T3" }, { 3, "T4" }, { 4, "T5" }, { 5, "T6" }, { 6, "T7" }, { 0, "CN" }
            };

            model.MaDatSanCoDinh = 0;
            model.MaNguoiDung = nd.MaNguoiDung;
            model.NgayBatDau = ngayBd;
            model.NgayKetThuc = ngayKt;
            model.CacThuTrongTuan = string.Join(", ", thu.OrderBy(t => t == 0 ? 7 : t).Select(t => tenThu[t]));
            model.TongSoBuoi = tongBuoi;
            model.PhanTramGiam = phanTramGiam;
            model.TongTien = tongTien;
            model.TienCoc = tienCoc;
            model.TrangThai = "DangHoatDong";
            model.NgayTao = DateTime.Now;

            using var tran = await db.Database.BeginTransactionAsync();
            try
            {
                db.DatSanCoDinhs.Add(model);
                await db.SaveChangesAsync();

                foreach (var (ngay, giaGio) in danhSachBuoiCoGia)
                {
                    decimal giaSanBuoi = Math.Round(giaGio * (decimal)soGio, 0);
                    decimal tienGiamBuoi = Math.Round(giaSanBuoi * phanTramGiam / 100m, 0);
                    decimal tongTienBuoi = giaSanBuoi - tienGiamBuoi;
                    decimal tienCocBuoi = Math.Round(tongTienBuoi * 0.3m, 0);

                    db.DatSans.Add(new DatSan
                    {
                        MaNguoiDung = nd.MaNguoiDung,
                        MaSan = model.MaSan,
                        MaDatSanCoDinh = model.MaDatSanCoDinh,
                        NgayDat = ngay,
                        GioBatDau = gioBd,
                        GioKetThuc = gioKt,
                        GiaSan = giaSanBuoi,
                        TienGiam = tienGiamBuoi,
                        TongTien = tongTienBuoi,
                        TienCoc = tienCocBuoi,
                        TrangThai = "ChoThanhToan",
                        GhiChu = string.IsNullOrWhiteSpace(ghiChu)
                            ? $"[Cố định #{model.MaDatSanCoDinh}]"
                            : $"[Cố định #{model.MaDatSanCoDinh}] {ghiChu.Trim()}",
                        NgayTao = DateTime.Now
                    });
                }

                await db.SaveChangesAsync();
                await tran.CommitAsync();

                TempData["Success"] = $"Đã tạo phiếu cố định #{model.MaDatSanCoDinh} gồm {tongBuoi} buổi (Cọc 30%: {tienCoc:N0}đ).";
                return RedirectToAction("LichSu", "DatSan", new { loai = "codinh" });
            }
            catch (Exception ex)
            {
                await tran.RollbackAsync();
                ViewBag.Loi = "Không thể lưu phiếu đặt sân cố định: " + (ex.InnerException?.Message ?? ex.Message);
                NapDuLieuForm();
                return View(model);
            }
        }

        // GET: /DatSanCoDinh/ChiTiet/5
        public IActionResult ChiTiet(int id)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var phieu = db.DatSanCoDinhs
                .Include(p => p.MaSanNavigation)
                .Include(p => p.DatSans)
                .FirstOrDefault(p => p.MaDatSanCoDinh == id && p.MaNguoiDung == nd.MaNguoiDung);

            if (phieu == null)
                return NotFound();

            phieu.DatSans = phieu.DatSans.OrderBy(d => d.NgayDat).ToList();
            return View(phieu);
        }

        // POST: /DatSanCoDinh/HuyPhieu/5
        [HttpPost]
        public IActionResult HuyPhieu(int id)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var phieu = db.DatSanCoDinhs
                .Include(p => p.DatSans)
                .FirstOrDefault(p => p.MaDatSanCoDinh == id && p.MaNguoiDung == nd.MaNguoiDung);

            if (phieu != null && phieu.TrangThai != "DaHuy")
            {
                phieu.TrangThai = "DaHuy";
                foreach (var buoi in phieu.DatSans)
                {
                    if (buoi.TrangThai == "ChoThanhToan")
                        buoi.TrangThai = "DaHuy";
                }
                db.SaveChanges();
                TempData["Success"] = $"Đã hủy phiếu cố định #{phieu.MaDatSanCoDinh}.";
            }

            return RedirectToAction("LichSu", "DatSan", new { loai = "codinh" });
        }
    }
}