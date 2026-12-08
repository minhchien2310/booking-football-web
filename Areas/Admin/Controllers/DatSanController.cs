using DatSanBanh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace DatSanBanh.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class DatSanController : Controller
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

        public IActionResult Index(string? trangThai = null)
        {
            if (!LaQuanTri())
            {
                TempData["Error"] = "Bạn không có quyền truy cập trang quản lý đặt sân!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            ViewBag.TrangThaiLoc = trangThai ?? "All";

            var query = db.DatSans
                .Include(d => d.MaNguoiDungNavigation)
                .Include(d => d.MaSanNavigation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(trangThai) && !trangThai.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(d => d.TrangThai == trangThai);
            }

            var dsDon = query.OrderByDescending(d => d.MaDatSan).ToList();
            return View(dsDon);
        }

        [HttpGet]
        public IActionResult ChiTiet(int id)
        {
            if (!LaQuanTri())
            {
                TempData["Error"] = "Bạn không có quyền truy cập trang quản lý đặt sân!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            var don = db.DatSans
                .Include(d => d.MaNguoiDungNavigation)
                .Include(d => d.MaSanNavigation)
                .Include(d => d.ChiTietDichVus)
                    .ThenInclude(ct => ct.MaDichVuNavigation)
                .FirstOrDefault(d => d.MaDatSan == id);

            if (don == null)
            {
                TempData["Error"] = "Không tìm thấy phiếu đặt sân!";
                return RedirectToAction("Index");
            }

            return View(don);
        }

        [HttpPost]
        public IActionResult DoiTrangThai(int id, string trangThaiMoi, string? trangThaiLoc = null)
        {
            if (!LaQuanTri())
            {
                TempData["Error"] = "Bạn không có quyền thực hiện thao tác này!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            var don = db.DatSans
                .Include(d => d.ChiTietDichVus)
                .FirstOrDefault(d => d.MaDatSan == id);

            if (don != null)
            {
                if (trangThaiMoi == "DaHuy" && don.TrangThai != "DaHuy")
                {
                    foreach (var ct in don.ChiTietDichVus)
                    {
                        var dv = db.DichVus.Find(ct.MaDichVu);
                        if (dv != null)
                        {
                            dv.SoLuongTon += ct.SoLuong;
                        }
                    }
                }

                don.TrangThai = trangThaiMoi;
                db.SaveChanges();
                TempData["Success"] = $"Đã cập nhật trạng thái phiếu #{don.MaDatSan}.";
            }

            return RedirectToAction("Index", new { trangThai = trangThaiLoc });
        }
    }
}