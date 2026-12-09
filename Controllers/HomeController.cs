using Microsoft.AspNetCore.Mvc;
using DatSanBanh.Models;

namespace DatSanBanh.Controllers
{
    public class HomeController : Controller
    {
        QuanLyDatSanBanhContext db = new QuanLyDatSanBanhContext();

        public IActionResult Index()
        {
            ViewBag.ds = db.SanBongs
                .Where(s => s.TrangThai == "HoatDong")
                .ToList();

            ViewBag.BangGia = db.BangGias
                .OrderBy(b => b.LoaiSan)
                .ThenBy(b => b.LaCuoiTuan)
                .ThenBy(b => b.GioBatDau)
                .ToList();

            return View();
        }
    }
}