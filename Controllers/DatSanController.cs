using DatSanBanh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace DatSanBanh.Controllers
{
    public class DatSanController : Controller
    {
        QuanLyDatSanBanhContext db = new QuanLyDatSanBanhContext();

        private NguoiDung? LayNguoiDungHienTai()
        {
            var session = HttpContext.Session.GetString("NguoiDung");
            if (string.IsNullOrEmpty(session)) return null;
            var ndSession = JsonConvert.DeserializeObject<NguoiDung>(session);
            if (ndSession == null) return null;

            return db.NguoiDungs.AsNoTracking()
                .FirstOrDefault(x => x.MaNguoiDung == ndSession.MaNguoiDung) ?? ndSession;
        }

        private IActionResult? KiemTraCanBoSungSdt(NguoiDung nd, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(nd.SoDienThoai))
            {
                TempData["ThongBaoCanSdt"] = "Vui lòng cập nhật số điện thoại trước khi đặt sân.";
                string targetReturnUrl = !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
                    ? returnUrl
                    : Url.Action("DatLich", "DatSan")!;

                return RedirectToAction("CapNhatSoDienThoai", "TaiKhoan", new { returnUrl = targetReturnUrl });
            }
            return null;
        }

        private decimal TinhTienTheoKhungGio(List<BangGia> bangGiaSan, int loaiSan, TimeSpan gioBd, TimeSpan gioKt)
        {
            if (gioKt <= gioBd) return 0m;

            var mocThoiGian = new SortedSet<TimeSpan> { gioBd, gioKt };
            foreach (var g in bangGiaSan)
            {
                if (!g.GioBatDau.HasValue || !g.GioKetThuc.HasValue) continue;

                var bgBd = g.GioBatDau.Value;
                var bgKt = g.GioKetThuc.Value;

                if (bgBd > gioBd && bgBd < gioKt) mocThoiGian.Add(bgBd);
                if (bgKt > gioBd && bgKt < gioKt) mocThoiGian.Add(bgKt);
            }

            var danhSachMoc = mocThoiGian.ToList();
            decimal tongTien = 0m;

            for (int i = 0; i < danhSachMoc.Count - 1; i++)
            {
                var doanBd = danhSachMoc[i];
                var doanKt = danhSachMoc[i + 1];
                var gioGiua = doanBd + TimeSpan.FromTicks((doanKt - doanBd).Ticks / 2);
                double soGioDoan = (doanKt - doanBd).TotalHours;

                var giaKhung = bangGiaSan.FirstOrDefault(g =>
                    g.GioBatDau.HasValue && g.GioKetThuc.HasValue &&
                    gioGiua >= g.GioBatDau.Value && gioGiua < g.GioKetThuc.Value);

                decimal donGiaGio = giaKhung?.GiaMoiGio ?? (loaiSan == 7 ? 500000m : 250000m);
                tongTien += donGiaGio * (decimal)soGioDoan;
            }

            return Math.Round(tongTien, 0);
        }

        // Chuyển thẳng vào form đặt sân lẻ (không hiện lại danh sách sân trung gian)
        [HttpGet]
        public IActionResult Index()
        {
            return RedirectToAction("DatLich");
        }

        // CHI TIẾT TỪNG SÂN (ĐỊA CHỈ + GOOGLE MAP + MÔ TẢ + ĐẶT SÂN / QUAY LẠI)
        [HttpGet]
        public IActionResult ChiTiet(int id)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem chi tiết sân!";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var chanSdt = KiemTraCanBoSungSdt(nd, Url.Action("ChiTiet", "DatSan", new { id }));
            if (chanSdt != null) return chanSdt;

            var san = db.SanBongs.FirstOrDefault(s => s.MaSan == id && s.TrangThai == "HoatDong");
            if (san == null)
            {
                TempData["Error"] = "Không tìm thấy sân bóng hoặc sân đang bảo trì.";
                return RedirectToAction("Index", "Home");
            }

            ViewBag.BangGiaSan = db.BangGias
                .Where(b => b.LoaiSan == san.LoaiSan)
                .OrderBy(b => b.LaCuoiTuan)
                .ThenBy(b => b.GioBatDau)
                .ToList();

            return View(san);
        }

        // TÌM SÂN TRỐNG THEO ĐỊA CHỈ, NGÀY, KHUNG GIỜ & LOẠI SÂN
        [HttpGet]
        public IActionResult TimSanTrong(DateTime? ngayDat, TimeSpan? gioBatDau, TimeSpan? gioKetThuc, int? loaiSan, string? diaChi)
        {
            DateTime ngayChon = (ngayDat ?? DateTime.Today).Date;
            if (ngayChon < DateTime.Today) ngayChon = DateTime.Today;

            int gioMacDinh = DateTime.Now.Hour + 1;
            if (ngayChon == DateTime.Today && gioMacDinh > 21)
            {
                ngayChon = DateTime.Today.AddDays(1);
                gioMacDinh = 17;
            }
            else if (ngayChon > DateTime.Today)
            {
                gioMacDinh = 17;
            }

            TimeSpan bd = gioBatDau ?? new TimeSpan(gioMacDinh, 0, 0);
            TimeSpan kt = gioKetThuc ?? bd.Add(TimeSpan.FromHours(1));

            ViewBag.NgayDat = ngayChon.ToString("yyyy-MM-dd");
            ViewBag.GioBatDau = bd;
            ViewBag.GioKetThuc = kt;
            ViewBag.LoaiSan = loaiSan;
            ViewBag.DiaChi = diaChi ?? "";

            if (kt <= bd)
            {
                ViewBag.Loi = "Giờ kết thúc phải lớn hơn giờ bắt đầu!";
                return View(new List<SanBong>());
            }

            if (bd < new TimeSpan(6, 0, 0) || kt > new TimeSpan(22, 0, 0))
            {
                ViewBag.Loi = "Sân chỉ hoạt động từ 06:00 đến 22:00.";
                return View(new List<SanBong>());
            }

            if (ngayChon == DateTime.Today && ngayChon.Add(bd) <= DateTime.Now)
            {
                ViewBag.Loi = $"Khung giờ {bd:hh\\:mm} hôm nay đã qua (hiện tại là {DateTime.Now:HH:mm}). Vui lòng chọn giờ muộn hơn!";
                return View(new List<SanBong>());
            }

            const string diaChiMacDinh = "180 Cao Lỗ, Phường 4, Quận 8, TP.HCM";

            var querySan = db.SanBongs.Where(s => s.TrangThai == "HoatDong");
            if (loaiSan.HasValue && (loaiSan.Value == 5 || loaiSan.Value == 7))
            {
                querySan = querySan.Where(s => s.LoaiSan == loaiSan.Value);
            }

            var dsSanHoatDong = querySan.OrderBy(s => s.MaSan).ToList();

            if (!string.IsNullOrWhiteSpace(diaChi))
            {
                string tuKhoa = diaChi.Trim();
                dsSanHoatDong = dsSanHoatDong
                    .Where(s =>
                    {
                        string dcHienThi = string.IsNullOrWhiteSpace(s.DiaChi) ? diaChiMacDinh : s.DiaChi;
                        return dcHienThi.Contains(tuKhoa, StringComparison.OrdinalIgnoreCase)
                            || (!string.IsNullOrEmpty(s.MoTa) && s.MoTa.Contains(tuKhoa, StringComparison.OrdinalIgnoreCase));
                    })
                    .ToList();
            }

            var maSanDaDat = db.DatSans
                .Where(d => d.NgayDat.HasValue && d.NgayDat.Value.Date == ngayChon
                         && d.TrangThai != "DaHuy"
                         && d.GioBatDau.HasValue && d.GioKetThuc.HasValue
                         && bd < d.GioKetThuc.Value && kt > d.GioBatDau.Value)
                .Select(d => d.MaSan)
                .Distinct()
                .ToList();

            var dsSanTrong = dsSanHoatDong
                .Where(s => !maSanDaDat.Contains(s.MaSan))
                .ToList();

            bool laCuoiTuan = ngayChon.DayOfWeek == DayOfWeek.Saturday || ngayChon.DayOfWeek == DayOfWeek.Sunday;
            var bangGiaNgay = db.BangGias.Where(g => g.LaCuoiTuan == laCuoiTuan).ToList();

            var bangTamTinh = new Dictionary<int, decimal>();
            foreach (var san in dsSanTrong)
            {
                var dsGiaLoai = bangGiaNgay.Where(g => g.LoaiSan == san.LoaiSan).ToList();
                bangTamTinh[san.MaSan] = TinhTienTheoKhungGio(dsGiaLoai, san.LoaiSan, bd, kt);
            }

            ViewBag.GiaTamTinh = bangTamTinh;
            ViewBag.DiaChiCumSan = diaChiMacDinh;

            return View(dsSanTrong);
        }

        // TRANG ĐẶT LỊCH SÂN LẺ (GET)
        [HttpGet]
        public IActionResult DatLich(int? maSan, DateTime? ngayDat = null, TimeSpan? gioBatDau = null, TimeSpan? gioKetThuc = null)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để đặt sân!";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            string returnUrl = maSan.HasValue
                ? Url.Action("DatLich", "DatSan", new { maSan = maSan.Value })!
                : Url.Action("DatLich", "DatSan")!;
            var chanSdt = KiemTraCanBoSungSdt(nd, returnUrl);
            if (chanSdt != null) return chanSdt;

            ViewBag.DanhSachSan = db.SanBongs.Where(s => s.TrangThai == "HoatDong").ToList();
            ViewBag.BangGia = db.BangGias.OrderBy(b => b.LoaiSan).ThenBy(b => b.LaCuoiTuan).ThenBy(b => b.GioBatDau).ToList();

            int gioMacDinh = DateTime.Now.Hour + 1;
            DateTime ngayMacDinh = DateTime.Today;
            if (gioMacDinh > 21)
            {
                ngayMacDinh = DateTime.Today.AddDays(1);
                gioMacDinh = 17;
            }

            var model = new DatSan
            {
                MaSan = maSan,
                NgayDat = (ngayDat.HasValue && ngayDat.Value.Date >= DateTime.Today) ? ngayDat.Value.Date : ngayMacDinh,
                GioBatDau = gioBatDau ?? new TimeSpan(gioMacDinh, 0, 0),
                GioKetThuc = gioKetThuc ?? new TimeSpan(gioMacDinh + 1, 0, 0)
            };
            return View(model);
        }

        // XỬ LÝ LƯU ĐƠN ĐẶT SÂN (POST)
        [HttpPost]
        public IActionResult DatLich(DatSan model)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
                return RedirectToAction("DangNhap", "TaiKhoan");

            string returnUrl = model.MaSan.HasValue
                ? Url.Action("DatLich", "DatSan", new { maSan = model.MaSan.Value })!
                : Url.Action("DatLich", "DatSan")!;
            var chanSdt = KiemTraCanBoSungSdt(nd, returnUrl);
            if (chanSdt != null) return chanSdt;

            ViewBag.DanhSachSan = db.SanBongs.Where(s => s.TrangThai == "HoatDong").ToList();
            ViewBag.BangGia = db.BangGias.OrderBy(b => b.LoaiSan).ThenBy(b => b.LaCuoiTuan).ThenBy(b => b.GioBatDau).ToList();

            if (!model.MaSan.HasValue || !model.NgayDat.HasValue || !model.GioBatDau.HasValue || !model.GioKetThuc.HasValue)
            {
                ViewBag.Loi = "Vui lòng chọn đầy đủ sân, ngày đá và khung giờ!";
                return View(model);
            }

            if (model.NgayDat.Value.Date < DateTime.Today)
            {
                ViewBag.Loi = "Không thể đặt sân cho ngày trong quá khứ!";
                return View(model);
            }

            DateTime thoiDiemBatDau = model.NgayDat.Value.Date.Add(model.GioBatDau.Value);
            if (thoiDiemBatDau <= DateTime.Now)
            {
                ViewBag.Loi = $"Khung giờ {model.GioBatDau.Value:hh\\:mm} hôm nay đã qua (hiện tại là {DateTime.Now:HH:mm}). Vui lòng chọn giờ muộn hơn!";
                return View(model);
            }

            if (model.GioKetThuc <= model.GioBatDau)
            {
                ViewBag.Loi = "Giờ kết thúc phải lớn hơn giờ bắt đầu!";
                return View(model);
            }

            if (model.GioBatDau < new TimeSpan(6, 0, 0) || model.GioKetThuc > new TimeSpan(22, 0, 0))
            {
                ViewBag.Loi = "Sân chỉ hoạt động từ 06:00 đến 22:00. Vui lòng chọn giờ kết thúc tối đa 22:00!";
                return View(model);
            }

            bool biTrungLich = db.DatSans.Any(d =>
                d.MaSan == model.MaSan &&
                d.NgayDat.HasValue && d.NgayDat.Value.Date == model.NgayDat.Value.Date &&
                d.TrangThai != "DaHuy" &&
                d.GioBatDau.HasValue && d.GioKetThuc.HasValue &&
                model.GioBatDau.Value < d.GioKetThuc.Value &&
                model.GioKetThuc.Value > d.GioBatDau.Value);

            if (biTrungLich)
            {
                ViewBag.Loi = "Khung giờ này sân đã có người đặt (hoặc đã có lịch đặt cố định)! Vui lòng chọn giờ hoặc sân khác.";
                return View(model);
            }

            var san = db.SanBongs.Find(model.MaSan.Value);
            if (san == null)
            {
                ViewBag.Loi = "Sân bóng không tồn tại!";
                return View(model);
            }

            bool laCuoiTuan = model.NgayDat.Value.DayOfWeek == DayOfWeek.Saturday ||
                              model.NgayDat.Value.DayOfWeek == DayOfWeek.Sunday;

            var dsGiaSan = db.BangGias
                .Where(g => g.LoaiSan == san.LoaiSan && g.LaCuoiTuan == laCuoiTuan)
                .ToList();

            decimal tongTienSan = TinhTienTheoKhungGio(dsGiaSan, san.LoaiSan, model.GioBatDau.Value, model.GioKetThuc.Value);

            model.MaDatSan = 0;
            model.MaNguoiDung = nd.MaNguoiDung;
            model.GiaSan = tongTienSan;
            model.TienGiam = 0;
            model.TongTien = model.GiaSan - model.TienGiam;
            model.TienCoc = Math.Round(model.TongTien * 0.3m, 0);
            model.TrangThai = "ChoThanhToan";
            model.HanGiuCho = DateTime.Now.AddMinutes(30);
            model.NgayTao = DateTime.Now;

            db.DatSans.Add(model);
            db.SaveChanges();

            TempData["Success"] = $"Đặt sân thành công! Tổng tiền: {model.TongTien:N0}đ (Cọc 30%: {model.TienCoc:N0}đ).";
            return RedirectToAction("LichSu");
        }

        // LỊCH SỬ ĐẶT SÂN CỦA KHÁCH HÀNG (GỒM ĐẶT LẺ & ĐẶT CỐ ĐỊNH)
        public IActionResult LichSu(string loai = "le")
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem lịch sử đặt sân!";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var dsDonLe = db.DatSans
                .Include(d => d.MaSanNavigation)
                .Where(d => d.MaNguoiDung == nd.MaNguoiDung && d.MaDatSanCoDinh == null)
                .OrderByDescending(d => d.NgayTao)
                .ToList();

            var dsCoDinh = db.DatSanCoDinhs
                .Include(p => p.MaSanNavigation)
                .Where(p => p.MaNguoiDung == nd.MaNguoiDung)
                .OrderByDescending(p => p.NgayTao)
                .ToList();

            ViewBag.DsCoDinh = dsCoDinh;
            ViewBag.LoaiDangChon = (loai == "codinh") ? "codinh" : "le";

            return View(dsDonLe);
        }

        // KHÁCH HÀNG HỦY ĐƠN KHI ĐANG CHỜ THANH TOÁN CỌC
        [HttpPost]
        public IActionResult HuyDon(int id)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null) return RedirectToAction("DangNhap", "TaiKhoan");

            var don = db.DatSans.FirstOrDefault(d => d.MaDatSan == id && d.MaNguoiDung == nd.MaNguoiDung);
            if (don != null && don.TrangThai == "ChoThanhToan")
            {
                don.TrangThai = "DaHuy";
                db.SaveChanges();
                TempData["Success"] = $"Đã hủy phiếu đặt sân #{don.MaDatSan}.";
            }
            return RedirectToAction("LichSu");
        }
    }
}