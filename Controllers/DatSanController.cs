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

        private void NapDuLieuDatLich()
        {
            ViewBag.DanhSachSan = db.SanBongs.Where(s => s.TrangThai == "HoatDong").ToList();
            ViewBag.BangGia = db.BangGias
                .OrderBy(b => b.LoaiSan)
                .ThenBy(b => b.LaCuoiTuan)
                .ThenBy(b => b.GioBatDau)
                .ToList();
            ViewBag.DanhSachDichVu = db.DichVus
                .Where(d => d.DangKinhDoanh == true && d.SoLuongTon > 0)
                .OrderBy(d => d.TenDichVu)
                .ToList();
        }

        [HttpGet]
        public IActionResult Index()
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để đặt sân!";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var chanSdt = KiemTraCanBoSungSdt(nd, Url.Action("Index", "DatSan"));
            if (chanSdt != null) return chanSdt;

            var dsSan = db.SanBongs
                .Where(s => s.TrangThai == "HoatDong")
                .OrderBy(s => s.MaSan)
                .ToList();

            ViewBag.BangGia = db.BangGias
                .OrderBy(b => b.LoaiSan)
                .ThenBy(b => b.LaCuoiTuan)
                .ThenBy(b => b.GioBatDau)
                .ToList();

            return View(dsSan);
        }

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
                return RedirectToAction("Index");
            }

            ViewBag.BangGiaSan = db.BangGias
                .Where(b => b.LoaiSan == san.LoaiSan)
                .OrderBy(b => b.LaCuoiTuan)
                .ThenBy(b => b.GioBatDau)
                .ToList();

            return View(san);
        }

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
                         && bd < d.GioKetThuc && kt > d.GioBatDau)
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
                decimal tong = 0;
                var dsGiaLoai = bangGiaNgay.Where(g => g.LoaiSan == san.LoaiSan).ToList();
                for (int h = bd.Hours; h < kt.Hours; h++)
                {
                    var gio = new TimeSpan(h, 0, 0);
                    var giaKhung = dsGiaLoai.FirstOrDefault(g => gio >= g.GioBatDau && gio < g.GioKetThuc);
                    tong += giaKhung != null ? giaKhung.GiaMoiGio : (san.LoaiSan == 7 ? 500000 : 250000);
                }
                bangTamTinh[san.MaSan] = tong;
            }

            ViewBag.GiaTamTinh = bangTamTinh;
            ViewBag.DiaChiCumSan = diaChiMacDinh;

            return View(dsSanTrong);
        }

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

            NapDuLieuDatLich();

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

        [HttpPost]
        public IActionResult DatLich(DatSan model, int[]? maDichVus, int[]? soLuongs)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để đặt sân!";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            string returnUrl = model.MaSan.HasValue
                ? Url.Action("DatLich", "DatSan", new { maSan = model.MaSan.Value })!
                : Url.Action("DatLich", "DatSan")!;
            var chanSdt = KiemTraCanBoSungSdt(nd, returnUrl);
            if (chanSdt != null) return chanSdt;

            NapDuLieuDatLich();

            var nguoiDungDb = DamBaoNguoiDungTrongDb(nd);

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
                model.GioBatDau < d.GioKetThuc &&
                model.GioKetThuc > d.GioBatDau);

            if (biTrungLich)
            {
                ViewBag.Loi = "Khung giờ này sân đã có người đặt! Vui lòng chọn giờ hoặc sân khác.";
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

            decimal tienSan = 0;
            for (int h = model.GioBatDau.Value.Hours; h < model.GioKetThuc.Value.Hours; h++)
            {
                var gioHienTai = new TimeSpan(h, 0, 0);
                var giaKhung = dsGiaSan.FirstOrDefault(g => gioHienTai >= g.GioBatDau && gioHienTai < g.GioKetThuc);
                tienSan += giaKhung != null ? giaKhung.GiaMoiGio : (san.LoaiSan == 7 ? 500000 : 250000);
            }

            using var tran = db.Database.BeginTransaction();
            try
            {
                var chiTietCanLuu = new List<(DichVu dv, int sl)>();
                decimal tienDichVu = 0;

                if (maDichVus != null && soLuongs != null)
                {
                    for (int i = 0; i < maDichVus.Length; i++)
                    {
                        int sl = (i < soLuongs.Length) ? soLuongs[i] : 0;
                        if (sl <= 0) continue;

                        var dv = db.DichVus.FirstOrDefault(d => d.MaDichVu == maDichVus[i] && d.DangKinhDoanh == true);
                        if (dv == null) continue;

                        if (sl > dv.SoLuongTon)
                        {
                            tran.Rollback();
                            ViewBag.Loi = $"Dịch vụ '{dv.TenDichVu}' chỉ còn {dv.SoLuongTon} {dv.DonViTinh}!";
                            return View(model);
                        }

                        tienDichVu += dv.DonGia * sl;
                        chiTietCanLuu.Add((dv, sl));
                    }
                }

                model.MaDatSan = 0;
                model.MaNguoiDung = nguoiDungDb.MaNguoiDung;
                model.GiaSan = Math.Round(tienSan, 0);
                model.TienGiam = 0;
                model.TongTien = Math.Round(tienSan + tienDichVu - model.TienGiam, 0);
                model.TienCoc = Math.Round(model.TongTien * 0.3m, 0);
                model.TrangThai = "ChoThanhToan";
                model.HanGiuCho = DateTime.Now.AddMinutes(30);
                model.NgayTao = DateTime.Now;

                db.DatSans.Add(model);
                db.SaveChanges();

                foreach (var item in chiTietCanLuu)
                {
                    db.ChiTietDichVus.Add(new ChiTietDichVu
                    {
                        MaDatSan = model.MaDatSan,
                        MaDichVu = item.dv.MaDichVu,
                        SoLuong = item.sl,
                        DonGiaLucDat = item.dv.DonGia
                    });
                    item.dv.SoLuongTon -= item.sl;
                }

                if (chiTietCanLuu.Count > 0)
                {
                    db.SaveChanges();
                }

                tran.Commit();
            }
            catch
            {
                tran.Rollback();
                ViewBag.Loi = "Có lỗi xảy ra khi giữ dịch vụ và tạo đơn. Vui lòng thử lại!";
                return View(model);
            }

            TempData["Success"] = $"Đặt sân thành công! Tổng tiền: {model.TongTien:N0}đ (Cọc 30%: {model.TienCoc:N0}đ).";
            return RedirectToAction("LichSu");
        }

        public IActionResult LichSu()
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem lịch sử đặt sân!";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var nguoiDungDb = db.NguoiDungs.AsNoTracking()
                .FirstOrDefault(u => (nd.MaNguoiDung > 0 && u.MaNguoiDung == nd.MaNguoiDung)
                                  || (!string.IsNullOrWhiteSpace(nd.Email) && u.Email == nd.Email)
                                  || (!string.IsNullOrWhiteSpace(nd.HoTen) && u.HoTen == nd.HoTen));
            int maNd = nguoiDungDb?.MaNguoiDung ?? nd.MaNguoiDung;

            var dsDon = db.DatSans
                .Include(d => d.MaSanNavigation)
                .Where(d => d.MaNguoiDung == maNd)
                .OrderByDescending(d => d.NgayTao)
                .ToList();

            // Nap du lieu goi dat san co dinh de view LichSu chia 2 tab rieng
            var danhSachGoiCoDinh = db.DatSanCoDinhs
                .Include(p => p.MaSanNavigation)
                .Include(p => p.DatSans)
                .Where(p => p.MaNguoiDung == maNd)
                .OrderByDescending(p => p.MaDatSanCoDinh)
                .ToList();

            var maCacGoi = danhSachGoiCoDinh.Select(g => g.MaDatSanCoDinh).ToList();

            ViewBag.DanhSachGoiCoDinh = danhSachGoiCoDinh;
            ViewBag.ThanhToanCoDinh = db.ThanhToans
                .Where(t => t.MaDatSanCoDinh.HasValue
                         && maCacGoi.Contains(t.MaDatSanCoDinh.Value)
                         && t.TrangThai == "ThanhCong")
                .ToList();

            return View(dsDon);
        }

        [HttpGet]
        public IActionResult ChiTietPhieu(int id)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem chi tiết phiếu đặt sân!";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var nguoiDungDb = db.NguoiDungs.AsNoTracking()
                .FirstOrDefault(u => (nd.MaNguoiDung > 0 && u.MaNguoiDung == nd.MaNguoiDung)
                                  || (!string.IsNullOrWhiteSpace(nd.Email) && u.Email == nd.Email)
                                  || (!string.IsNullOrWhiteSpace(nd.HoTen) && u.HoTen == nd.HoTen));
            int maNd = nguoiDungDb?.MaNguoiDung ?? nd.MaNguoiDung;

            var don = db.DatSans
                .Include(d => d.MaSanNavigation)
                .Include(d => d.ChiTietDichVus)
                    .ThenInclude(ct => ct.MaDichVuNavigation)
                .FirstOrDefault(d => d.MaDatSan == id && d.MaNguoiDung == maNd);

            if (don == null)
            {
                TempData["Error"] = "Không tìm thấy phiếu đặt sân!";
                return RedirectToAction("LichSu");
            }

            ViewBag.DanhSachThanhToan = db.ThanhToans
                .Where(t => t.MaDatSan == don.MaDatSan)
                .OrderByDescending(t => t.ThoiGianThanhToan)
                .ToList();

            return View(don);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult XacNhanDaChuyenCoc(int id)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xác nhận thanh toán cọc!";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var nguoiDungDb = DamBaoNguoiDungTrongDb(nd);

            var don = db.DatSans
                .FirstOrDefault(d => d.MaDatSan == id && d.MaNguoiDung == nguoiDungDb.MaNguoiDung);

            if (don == null)
            {
                TempData["Error"] = "Không tìm thấy phiếu đặt sân!";
                return RedirectToAction("LichSu");
            }

            if (don.TrangThai == "DaHuy")
            {
                TempData["Error"] = "Phiếu đặt sân đã hủy, không thể xác nhận cọc.";
                return RedirectToAction("ChiTietPhieu", new { id = don.MaDatSan });
            }

            decimal soTienCoc = don.TienCoc > 0
                ? don.TienCoc
                : Math.Round(don.TongTien * 0.3m, 0);

            don.TienCoc = soTienCoc;
            don.TrangThai = "DaCoc";

            bool daGhiNhanCoc = db.ThanhToans.Any(t =>
                t.MaDatSan == don.MaDatSan &&
                t.LoaiThanhToan == "TienCoc" &&
                t.TrangThai == "ThanhCong");

            if (!daGhiNhanCoc && soTienCoc > 0)
            {
                db.ThanhToans.Add(new ThanhToan
                {
                    MaDatSan = don.MaDatSan,
                    SoTien = soTienCoc,
                    PhuongThuc = "VietQR",
                    LoaiThanhToan = "TienCoc",
                    TrangThai = "ThanhCong",
                    ThoiGianThanhToan = DateTime.Now
                });
            }

            db.SaveChanges();
            TempData["Success"] = $"Đã xác nhận thanh toán tiền cọc {soTienCoc:N0}đ cho phiếu #{don.MaDatSan}.";
            return RedirectToAction("ChiTietPhieu", new { id = don.MaDatSan });
        }

        [HttpPost]
        public IActionResult HuyDon(int id)
        {
            var nd = LayNguoiDungHienTai();
            if (nd == null) return RedirectToAction("DangNhap", "TaiKhoan");

            var nguoiDungDb = db.NguoiDungs.AsNoTracking()
                .FirstOrDefault(u => (nd.MaNguoiDung > 0 && u.MaNguoiDung == nd.MaNguoiDung)
                                  || (!string.IsNullOrWhiteSpace(nd.Email) && u.Email == nd.Email)
                                  || (!string.IsNullOrWhiteSpace(nd.HoTen) && u.HoTen == nd.HoTen));
            int maNd = nguoiDungDb?.MaNguoiDung ?? nd.MaNguoiDung;

            var don = db.DatSans
                .Include(d => d.ChiTietDichVus)
                .FirstOrDefault(d => d.MaDatSan == id && d.MaNguoiDung == maNd);

            if (don != null && don.TrangThai == "ChoThanhToan")
            {
                foreach (var ct in don.ChiTietDichVus)
                {
                    var dv = db.DichVus.Find(ct.MaDichVu);
                    if (dv != null)
                    {
                        dv.SoLuongTon += ct.SoLuong;
                    }
                }
                don.TrangThai = "DaHuy";
                db.SaveChanges();
                TempData["Success"] = $"Đã hủy phiếu đặt sân #{don.MaDatSan}.";
            }
            return RedirectToAction("LichSu");
        }
    }
}