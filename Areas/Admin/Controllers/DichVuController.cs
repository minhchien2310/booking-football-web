using DatSanBanh.Models;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace DatSanBanh.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class DichVuController : Controller
    {
        QuanLyDatSanBanhContext db = new QuanLyDatSanBanhContext();

        private bool LaAdmin()
        {
            var session = HttpContext.Session.GetString("NguoiDung");
            if (string.IsNullOrEmpty(session)) return false;
            var nd = JsonConvert.DeserializeObject<NguoiDung>(session);
            if (nd == null || string.IsNullOrWhiteSpace(nd.VaiTro)) return false;

            var role = nd.VaiTro.Trim();
            return role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                || role.Equals("QuanTri", StringComparison.OrdinalIgnoreCase)
                || role.Equals("QuanTriVien", StringComparison.OrdinalIgnoreCase)
                || role.Equals("ChuSan", StringComparison.OrdinalIgnoreCase);
        }

        [HttpGet]
        public IActionResult Index()
        {
            if (!LaAdmin())
            {
                TempData["Error"] = "Bạn không có quyền truy cập trang quản lý dịch vụ!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            var ds = db.DichVus.OrderByDescending(d => d.MaDichVu).ToList();
            return View(ds);
        }

        [HttpPost]
        public IActionResult Them(string tenDichVu, string donViTinh, decimal donGia, int soLuongTon, bool dangKinhDoanh = true)
        {
            if (!LaAdmin()) return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            if (string.IsNullOrWhiteSpace(tenDichVu) || donGia < 0 || soLuongTon < 0)
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ tên dịch vụ, đơn giá và số lượng tồn hợp lệ!";
                return RedirectToAction("Index");
            }

            db.DichVus.Add(new DichVu
            {
                TenDichVu = tenDichVu.Trim(),
                DonViTinh = string.IsNullOrWhiteSpace(donViTinh) ? "Phần" : donViTinh.Trim(),
                DonGia = donGia,
                SoLuongTon = soLuongTon,
                DangKinhDoanh = dangKinhDoanh
            });
            db.SaveChanges();

            TempData["Success"] = "Đã thêm dịch vụ mới!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Sua(int maDichVu, string tenDichVu, string donViTinh, decimal donGia, int soLuongTon, bool dangKinhDoanh)
        {
            if (!LaAdmin()) return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var dv = db.DichVus.Find(maDichVu);
            if (dv == null) return RedirectToAction("Index");

            dv.TenDichVu = tenDichVu.Trim();
            dv.DonViTinh = string.IsNullOrWhiteSpace(donViTinh) ? "Phần" : donViTinh.Trim();
            dv.DonGia = donGia;
            dv.SoLuongTon = soLuongTon;
            dv.DangKinhDoanh = dangKinhDoanh;
            db.SaveChanges();

            TempData["Success"] = "Đã cập nhật thông tin dịch vụ!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Xoa(int id)
        {
            if (!LaAdmin()) return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var dv = db.DichVus.Find(id);
            if (dv != null)
            {
                bool daDung = db.ChiTietDichVus.Any(ct => ct.MaDichVu == id);
                if (daDung)
                {
                    dv.DangKinhDoanh = false;
                    db.SaveChanges();
                    TempData["Success"] = "Dịch vụ đã có phiếu đặt sân nên đã chuyển sang trạng thái Ngừng bán.";
                }
                else
                {
                    db.DichVus.Remove(dv);
                    db.SaveChanges();
                    TempData["Success"] = "Đã xóa dịch vụ!";
                }
            }
            return RedirectToAction("Index");
        }
    }
}