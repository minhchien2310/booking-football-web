using DatSanBanh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace DatSanBanh.Areas.Admin.Controllers
{
    public class ChiTietThongKeItem
    {
        public string MaHienThi { get; set; } = "";
        public string Loai { get; set; } = "DonLe";
        public string TenKhachHang { get; set; } = "";
        public string TenSan { get; set; } = "";
        public DateTime Ngay { get; set; }
        public TimeSpan? GioBatDau { get; set; }
        public TimeSpan? GioKetThuc { get; set; }
        public string TrangThaiMa { get; set; } = "";
        public string TrangThaiText { get; set; } = "";
        public decimal TienGoc { get; set; }
        public decimal TienGhiNhan { get; set; }
    }

    [Area("Admin")]
    public class ThongKeController : Controller
    {
        QuanLyDatSanBanhContext db = new QuanLyDatSanBanhContext();

        private bool LaQuanTri()
        {
            var session = HttpContext.Session.GetString("NguoiDung");
            if (string.IsNullOrEmpty(session)) return false;
            var nd = JsonConvert.DeserializeObject<NguoiDung>(session);
            if (nd == null || string.IsNullOrWhiteSpace(nd.VaiTro)) return false;

            var role = nd.VaiTro.Trim();
            return role.Equals("QuanTri", StringComparison.OrdinalIgnoreCase)
                || role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                || role.Equals("NhanVien", StringComparison.OrdinalIgnoreCase);
        }

        private static decimal TinhTienDonLeGhiNhan(DatSan don)
        {
            if (string.IsNullOrWhiteSpace(don.TrangThai)) return 0m;

            if (don.TrangThai == "DaCoc")
            {
                return don.TienCoc > 0 ? don.TienCoc : Math.Round(don.GiaSan * 0.3m, 0);
            }

            if (don.TrangThai == "DaNhanSan" || don.TrangThai == "HoanThanh")
            {
                return don.GiaSan > 0 ? don.GiaSan : don.TongTien;
            }

            return 0m;
        }

        public IActionResult Index(DateTime? ngayChon = null)
        {
            if (!LaQuanTri())
            {
                TempData["Error"] = "Bạn không có quyền truy cập trang thống kê!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            DateTime refDate = (ngayChon ?? DateTime.Today).Date;
            ViewBag.NgayChon = refDate.ToString("yyyy-MM-dd");

            int diffThu2 = ((int)refDate.DayOfWeek + 6) % 7;
            DateTime dauTuan = refDate.AddDays(-diffThu2).Date;
            DateTime cuoiTuan = dauTuan.AddDays(6).Date;

            DateTime dauThang = new DateTime(refDate.Year, refDate.Month, 1);
            DateTime cuoiThang = dauThang.AddMonths(1).AddDays(-1);

            var trangThaiDonLeHopLe = new[] { "DaCoc", "DaNhanSan", "HoanThanh" };

            // 1. Phiếu đặt sân lẻ (không thuộc gói cố định)
            var dsDonLe = db.DatSans.AsNoTracking()
                .Include(d => d.MaSanNavigation)
                .Include(d => d.MaNguoiDungNavigation)
                .Where(d => d.MaDatSanCoDinh == null
                         && d.NgayDat.HasValue
                         && !string.IsNullOrEmpty(d.TrangThai)
                         && trangThaiDonLeHopLe.Contains(d.TrangThai))
                .ToList();

            var danhSachChiTiet = new List<ChiTietThongKeItem>();

            foreach (var don in dsDonLe)
            {
                decimal tienGhiNhan = TinhTienDonLeGhiNhan(don);
                string ttText = don.TrangThai switch
                {
                    "DaCoc" => "Đã cọc (tính cọc)",
                    "DaNhanSan" => "Đã nhận sân",
                    "HoanThanh" => "Hoàn thành",
                    _ => don.TrangThai ?? ""
                };

                danhSachChiTiet.Add(new ChiTietThongKeItem
                {
                    MaHienThi = $"#{don.MaDatSan}",
                    Loai = "DonLe",
                    TenKhachHang = don.MaNguoiDungNavigation?.HoTen ?? $"Khách #{don.MaNguoiDung}",
                    TenSan = don.MaSanNavigation?.TenSan ?? $"Sân #{don.MaSan}",
                    Ngay = don.NgayDat!.Value.Date,
                    GioBatDau = don.GioBatDau,
                    GioKetThuc = don.GioKetThuc,
                    TrangThaiMa = don.TrangThai ?? "",
                    TrangThaiText = ttText,
                    TienGoc = don.GiaSan > 0 ? don.GiaSan : don.TongTien,
                    TienGhiNhan = tienGhiNhan
                });
            }

            // 2. Gom mỗi gói đặt sân cố định thành 1 dòng duy nhất
            var dsGoiCoDinh = db.DatSanCoDinhs.AsNoTracking()
                .Include(g => g.MaSanNavigation)
                .Include(g => g.MaNguoiDungNavigation)
                .Where(g => g.TrangThai != "DaHuy")
                .ToList();

            var maCacGoi = dsGoiCoDinh.Select(g => g.MaDatSanCoDinh).ToList();
            var thanhToanGoiThanhCong = db.ThanhToans.AsNoTracking()
                .Where(t => t.MaDatSanCoDinh.HasValue
                         && maCacGoi.Contains(t.MaDatSanCoDinh.Value)
                         && t.TrangThai == "ThanhCong")
                .OrderByDescending(t => t.ThoiGianThanhToan)
                .ToList();

            foreach (var goi in dsGoiCoDinh)
            {
                var cacGdGoi = thanhToanGoiThanhCong
                    .Where(t => t.MaDatSanCoDinh == goi.MaDatSanCoDinh)
                    .ToList();

                decimal tongDaTra = cacGdGoi.Sum(t => t.SoTien);
                bool daThanhToanGoi = goi.TrangThai == "HoanThanh" || (goi.TongTien > 0 && tongDaTra >= goi.TongTien);
                if (!daThanhToanGoi) continue;

                DateTime ngayGhiNhan = cacGdGoi.FirstOrDefault()?.ThoiGianThanhToan.Date
                    ?? goi.NgayTao?.Date
                    ?? goi.NgayBatDau?.Date
                    ?? DateTime.Today;

                danhSachChiTiet.Add(new ChiTietThongKeItem
                {
                    MaHienThi = $"Gói #{goi.MaDatSanCoDinh}",
                    Loai = "CoDinh",
                    TenKhachHang = goi.MaNguoiDungNavigation?.HoTen ?? $"Khách #{goi.MaNguoiDung}",
                    TenSan = goi.MaSanNavigation?.TenSan ?? $"Sân #{goi.MaSan}",
                    Ngay = ngayGhiNhan,
                    GioBatDau = goi.GioBatDau,
                    GioKetThuc = goi.GioKetThuc,
                    TrangThaiMa = "HoanThanh",
                    TrangThaiText = $"Gói cố định ({goi.TongSoBuoi} buổi)",
                    TienGoc = goi.TongTien,
                    TienGhiNhan = goi.TongTien
                });
            }

            var itemNgay = danhSachChiTiet.Where(x => x.Ngay == refDate).ToList();
            var itemTuan = danhSachChiTiet.Where(x => x.Ngay >= dauTuan && x.Ngay <= cuoiTuan).ToList();
            var itemThang = danhSachChiTiet.Where(x => x.Ngay >= dauThang && x.Ngay <= cuoiThang).ToList();

            ViewBag.TienSanNgay = itemNgay.Sum(x => x.TienGhiNhan);
            ViewBag.SoDonNgay = itemNgay.Count;

            ViewBag.TienSanTuan = itemTuan.Sum(x => x.TienGhiNhan);
            ViewBag.SoDonTuan = itemTuan.Count;
            ViewBag.KhoangTuan = $"{dauTuan:dd/MM/yyyy} - {cuoiTuan:dd/MM/yyyy}";

            ViewBag.TienSanThang = itemThang.Sum(x => x.TienGhiNhan);
            ViewBag.SoDonThang = itemThang.Count;
            ViewBag.KhoangThang = $"Tháng {refDate.Month:00}/{refDate.Year}";

            ViewBag.DanhSachChiTietThang = itemThang
                .OrderByDescending(x => x.Ngay)
                .ThenByDescending(x => x.MaHienThi)
                .ToList();

            return View();
        }
    }
}