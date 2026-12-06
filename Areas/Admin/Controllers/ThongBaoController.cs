using DatSanBanh.Models;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace DatSanBanh.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ThongBaoController : Controller
    {
        QuanLyDatSanBanhContext db = new QuanLyDatSanBanhContext();

        private bool LaQuanTriHoacNhanVien()
        {
            var session = HttpContext.Session.GetString("NguoiDung");
            if (string.IsNullOrEmpty(session)) return false;
            var nd = JsonConvert.DeserializeObject<NguoiDung>(session);
            return nd != null && (nd.VaiTro == "QuanTri" || nd.VaiTro == "NhanVien");
        }

        // GET: /Admin/ThongBao
        public IActionResult Index()
        {
            if (!LaQuanTriHoacNhanVien())
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var ds = db.ThongBaos
                .OrderByDescending(t => t.NgayTao)
                .ToList();

            return View(ds);
        }

        // GET: /Admin/ThongBao/Create
        [HttpGet]
        public IActionResult Them()
        {
            if (!LaQuanTriHoacNhanVien())
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            return View(new ThongBao
            {
                TuNgay = DateTime.Today,
                HienThi = true
            });
        }

        // POST: /Admin/ThongBao/Create
        [HttpPost]
        public IActionResult Them(ThongBao model, bool hienThiCheck = true)
        {
            if (!LaQuanTriHoacNhanVien())
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            if (string.IsNullOrWhiteSpace(model.TieuDe) || string.IsNullOrWhiteSpace(model.NoiDung))
            {
                ViewBag.Loi = "Vui lòng nhập đầy đủ tiêu đề và nội dung thông báo!";
                return View(model);
            }

            if (model.TuNgay.HasValue && model.DenNgay.HasValue && model.DenNgay.Value.Date < model.TuNgay.Value.Date)
            {
                ViewBag.Loi = "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu!";
                return View(model);
            }

            model.MaThongBao = 0;
            model.TieuDe = model.TieuDe.Trim();
            model.NoiDung = model.NoiDung.Trim();
            model.HienThi = hienThiCheck;
            model.NgayTao = DateTime.Now;

            db.ThongBaos.Add(model);
            db.SaveChanges();

            TempData["Success"] = "Đã đăng thông báo mới lên trang chủ!";
            return RedirectToAction("Index");
        }

        // GET: /Admin/ThongBao/Edit/5
        [HttpGet]
        public IActionResult Sua(int id)
        {
            if (!LaQuanTriHoacNhanVien())
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var tb = db.ThongBaos.Find(id);
            if (tb == null) return NotFound();

            return View(tb);
        }

        // POST: /Admin/ThongBao/Edit/5
        [HttpPost]
        public IActionResult Sua(ThongBao model, bool hienThiCheck = false)
        {
            if (!LaQuanTriHoacNhanVien())
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var tb = db.ThongBaos.Find(model.MaThongBao);
            if (tb == null) return NotFound();

            if (string.IsNullOrWhiteSpace(model.TieuDe) || string.IsNullOrWhiteSpace(model.NoiDung))
            {
                ViewBag.Loi = "Vui lòng nhập đầy đủ tiêu đề và nội dung thông báo!";
                return View(model);
            }

            if (model.TuNgay.HasValue && model.DenNgay.HasValue && model.DenNgay.Value.Date < model.TuNgay.Value.Date)
            {
                ViewBag.Loi = "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu!";
                return View(model);
            }

            tb.TieuDe = model.TieuDe.Trim();
            tb.NoiDung = model.NoiDung.Trim();
            tb.TuNgay = model.TuNgay;
            tb.DenNgay = model.DenNgay;
            tb.HienThi = hienThiCheck;

            db.SaveChanges();

            TempData["Success"] = $"Đã cập nhật thông báo #{tb.MaThongBao}.";
            return RedirectToAction("Index");
        }

        // POST: /Admin/ThongBao/DoiTrangThai/5 (Bật / Tắt hiển thị nhanh)
        [HttpPost]
        public IActionResult DoiTrangThai(int id)
        {
            if (!LaQuanTriHoacNhanVien())
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var tb = db.ThongBaos.Find(id);
            if (tb != null)
            {
                tb.HienThi = !(tb.HienThi ?? false);
                db.SaveChanges();
                TempData["Success"] = tb.HienThi == true
                    ? $"Đã bật hiển thị thông báo #{tb.MaThongBao}."
                    : $"Đã ẩn thông báo #{tb.MaThongBao}.";
            }

            return RedirectToAction("Index");
        }

        // POST: /Admin/ThongBao/Delete/5
        [HttpPost]
        public IActionResult Xoa(int id)
        {
            if (!LaQuanTriHoacNhanVien())
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });

            var tb = db.ThongBaos.Find(id);
            if (tb != null)
            {
                db.ThongBaos.Remove(tb);
                db.SaveChanges();
                TempData["Success"] = $"Đã xóa thông báo #{id}.";
            }

            return RedirectToAction("Index");
        }
    }
}