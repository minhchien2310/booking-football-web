using DatSanBanh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace DatSanBanh.Areas.Admin.Controllers
{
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

        private static decimal TinhTienSanGhiNhan(DatSan don)
        {
            if (string.IsNullOrWhiteSpace(don.TrangThai)) return 0m;

            if (don.TrangThai == "DaCoc")
            {
                return don.TienCoc > 0 ? don.TienCoc : Math.Round(don.GiaSan * 0.3m, 0);
            }

            if (don.TrangThai == "DaNhanSan" || don.TrangThai == "HoanThanh")
            {
                return don.GiaSan;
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

            // Tính đầu tuần (Thứ 2) đến cuối tuần (Chủ nhật)
            int diffThu2 = ((int)refDate.DayOfWeek + 6) % 7;
            DateTime dauTuan = refDate.AddDays(-diffThu2).Date;
            DateTime cuoiTuan = dauTuan.AddDays(6).Date;

            // Tính đầu tháng đến cuối tháng
            DateTime dauThang = new DateTime(refDate.Year, refDate.Month, 1);
            DateTime cuoiThang = dauThang.AddMonths(1).AddDays(-1);

            var trangThaiHopLe = new[] { "DaCoc", "DaNhanSan", "HoanThanh" };

            var dsDonHopLe = db.DatSans
                .Include(d => d.MaSanNavigation)
                .Include(d => d.MaNguoiDungNavigation)
                .Where(d => d.NgayDat.HasValue
                         && !string.IsNullOrEmpty(d.TrangThai)
                         && trangThaiHopLe.Contains(d.TrangThai))
                .ToList();

            var donNgay = dsDonHopLe
                .Where(d => d.NgayDat!.Value.Date == refDate)
                .ToList();

            var donTuan = dsDonHopLe
                .Where(d => d.NgayDat!.Value.Date >= dauTuan && d.NgayDat!.Value.Date <= cuoiTuan)
                .ToList();

            var donThang = dsDonHopLe
                .Where(d => d.NgayDat!.Value.Date >= dauThang && d.NgayDat!.Value.Date <= cuoiThang)
                .ToList();

            ViewBag.TienSanNgay = donNgay.Sum(d => TinhTienSanGhiNhan(d));
            ViewBag.SoDonNgay = donNgay.Count;

            ViewBag.TienSanTuan = donTuan.Sum(d => TinhTienSanGhiNhan(d));
            ViewBag.SoDonTuan = donTuan.Count;
            ViewBag.KhoangTuan = $"{dauTuan:dd/MM/yyyy} - {cuoiTuan:dd/MM/yyyy}";

            ViewBag.TienSanThang = donThang.Sum(d => TinhTienSanGhiNhan(d));
            ViewBag.SoDonThang = donThang.Count;
            ViewBag.KhoangThang = $"Tháng {refDate.Month:00}/{refDate.Year}";

            ViewBag.DanhSachDonThang = donThang
                .OrderByDescending(d => d.NgayDat)
                .ThenByDescending(d => d.MaDatSan)
                .ToList();

            return View();
        }
    }
}