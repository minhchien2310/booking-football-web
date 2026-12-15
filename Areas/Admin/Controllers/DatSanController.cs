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

        public IActionResult Index(string? trangThai = null, string? tuKhoa = null, DateTime? ngayDat = null, TimeSpan? gioTu = null, TimeSpan? gioDen = null)
        {
            if (!LaQuanTri())
            {
                TempData["Error"] = "Bạn không có quyền truy cập trang quản lý đặt sân!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            ViewBag.TrangThaiLoc = trangThai ?? "All";
            ViewBag.TuKhoa = tuKhoa ?? "";
            ViewBag.NgayDatLoc = ngayDat?.ToString("yyyy-MM-dd") ?? "";
            ViewBag.GioTuLoc = gioTu.HasValue ? gioTu.Value.ToString(@"hh\:mm") : "";
            ViewBag.GioDenLoc = gioDen.HasValue ? gioDen.Value.ToString(@"hh\:mm") : "";

            var query = db.DatSans
                .Include(d => d.MaNguoiDungNavigation)
                .Include(d => d.MaSanNavigation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(trangThai) && !trangThai.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(d => d.TrangThai == trangThai);
            }

            var dsDon = query.OrderByDescending(d => d.MaDatSan).ToList();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string key = tuKhoa.Trim();
                dsDon = dsDon.Where(d =>
                    d.MaDatSan.ToString().Contains(key, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrWhiteSpace(d.MaNguoiDungNavigation?.HoTen) && d.MaNguoiDungNavigation.HoTen.Contains(key, StringComparison.OrdinalIgnoreCase))
                    || (!string.IsNullOrWhiteSpace(d.MaNguoiDungNavigation?.SoDienThoai) && d.MaNguoiDungNavigation.SoDienThoai.Contains(key, StringComparison.OrdinalIgnoreCase))
                    || (!string.IsNullOrWhiteSpace(d.MaSanNavigation?.TenSan) && d.MaSanNavigation.TenSan.Contains(key, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            if (ngayDat.HasValue)
            {
                DateTime targetDate = ngayDat.Value.Date;
                dsDon = dsDon.Where(d =>
                    d.NgayDat.HasValue && d.NgayDat.Value.Date == targetDate
                ).ToList();
            }

            if (gioTu.HasValue || gioDen.HasValue)
            {
                TimeSpan tu = gioTu ?? new TimeSpan(0, 0, 0);
                TimeSpan den = gioDen ?? new TimeSpan(23, 59, 59);
                dsDon = dsDon.Where(d =>
                    d.GioBatDau.HasValue && d.GioKetThuc.HasValue
                    && d.GioBatDau.Value < den
                    && d.GioKetThuc.Value > tu
                ).ToList();
            }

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
                .Include(d => d.MaDatSanCoDinhNavigation)
                .Include(d => d.ChiTietDichVus)
                    .ThenInclude(ct => ct.MaDichVuNavigation)
                .FirstOrDefault(d => d.MaDatSan == id);

            if (don == null)
            {
                TempData["Error"] = "Không tìm thấy phiếu đặt sân!";
                return RedirectToAction("Index");
            }

            ViewBag.DanhSachDichVu = db.DichVus
                .Where(dv => dv.DangKinhDoanh == true)
                .OrderBy(dv => dv.TenDichVu)
                .ToList();

            var dsThanhToan = don.MaDatSanCoDinh.HasValue
                ? db.ThanhToans
                    .Where(t => t.MaDatSan == don.MaDatSan || t.MaDatSanCoDinh == don.MaDatSanCoDinh.Value)
                    .OrderByDescending(t => t.ThoiGianThanhToan)
                    .ToList()
                : db.ThanhToans
                    .Where(t => t.MaDatSan == don.MaDatSan)
                    .OrderByDescending(t => t.ThoiGianThanhToan)
                    .ToList();

            ViewBag.DanhSachThanhToan = dsThanhToan;

            return View(don);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DuyetMinhChung(int maThanhToan, int maDatSan)
        {
            if (!LaQuanTri())
            {
                TempData["Error"] = "Bạn không có quyền thực hiện thao tác này!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            var tt = await db.ThanhToans.FirstOrDefaultAsync(t => t.MaThanhToan == maThanhToan);
            if (tt == null)
            {
                TempData["Error"] = "Không tìm thấy bản ghi thanh toán.";
                return RedirectToAction("ChiTiet", new { id = maDatSan });
            }

            tt.TrangThai = "ThanhCong";

            if (tt.MaDatSanCoDinh.HasValue)
            {
                var goiCoDinh = await db.DatSanCoDinhs
                    .Include(g => g.DatSans)
                    .FirstOrDefaultAsync(g => g.MaDatSanCoDinh == tt.MaDatSanCoDinh.Value);

                if (goiCoDinh != null && goiCoDinh.TrangThai != "DaHuy")
                {
                    decimal tongThanhCongGoi = await db.ThanhToans
                        .Where(x => x.MaDatSanCoDinh == goiCoDinh.MaDatSanCoDinh && x.TrangThai == "ThanhCong")
                        .SumAsync(x => x.SoTien);

                    goiCoDinh.TienCoc = tongThanhCongGoi;
                    if (goiCoDinh.TongTien <= 0 || tongThanhCongGoi >= goiCoDinh.TongTien)
                    {
                        goiCoDinh.TrangThai = "HoanThanh";
                    }

                    foreach (var buoi in goiCoDinh.DatSans)
                    {
                        if (buoi.TrangThai != "DaHuy")
                        {
                            buoi.TrangThai = "DaCoc";
                        }
                    }
                }
            }

            int idDon = tt.MaDatSan ?? maDatSan;
            var don = await db.DatSans
                .Include(d => d.ChiTietDichVus)
                .FirstOrDefaultAsync(d => d.MaDatSan == idDon);

            if (don != null && don.TrangThai != "DaHuy" && !don.MaDatSanCoDinh.HasValue)
            {
                decimal tienDv = don.ChiTietDichVus?.Sum(x => x.SoLuong * x.DonGiaLucDat) ?? 0m;
                decimal tongTien = don.TongTien > 0 ? don.TongTien : Math.Max(0m, (don.GiaSan - don.TienGiam) + tienDv);

                decimal daTraThanhCong = await db.ThanhToans
                    .Where(x => x.MaDatSan == don.MaDatSan && x.TrangThai == "ThanhCong")
                    .SumAsync(x => x.SoTien);

                if (tongTien > 0 && daTraThanhCong >= tongTien)
                {
                    don.TrangThai = "HoanThanh";
                }
            }

            await db.SaveChangesAsync();
            TempData["Success"] = $"Đã duyệt thanh toán #{tt.MaThanhToan}.";
            return RedirectToAction("ChiTiet", new { id = maDatSan });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TuChoiMinhChung(int maThanhToan, int maDatSan)
        {
            if (!LaQuanTri())
            {
                TempData["Error"] = "Bạn không có quyền thực hiện thao tác này!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            var tt = await db.ThanhToans.FirstOrDefaultAsync(t => t.MaThanhToan == maThanhToan);
            if (tt == null)
            {
                TempData["Error"] = "Không tìm thấy bản ghi thanh toán.";
                return RedirectToAction("ChiTiet", new { id = maDatSan });
            }

            tt.TrangThai = "ThatBai";
            await db.SaveChangesAsync();

            TempData["Success"] = $"Đã từ chối hình minh chứng thanh toán #{tt.MaThanhToan}.";
            return RedirectToAction("ChiTiet", new { id = maDatSan });
        }

        [HttpPost]
        public IActionResult ThemDichVu(int maDatSan, int maDichVu, int soLuong)
        {
            if (!LaQuanTri())
            {
                TempData["Error"] = "Bạn không có quyền thực hiện thao tác này!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            if (soLuong <= 0)
            {
                TempData["Error"] = "Số lượng dịch vụ thêm phải lớn hơn 0!";
                return RedirectToAction("ChiTiet", new { id = maDatSan });
            }

            using var tran = db.Database.BeginTransaction();
            try
            {
                var don = db.DatSans
                    .Include(d => d.ChiTietDichVus)
                    .FirstOrDefault(d => d.MaDatSan == maDatSan);

                if (don == null)
                {
                    tran.Rollback();
                    TempData["Error"] = "Không tìm thấy phiếu đặt sân!";
                    return RedirectToAction("Index");
                }

                if (don.TrangThai == "DaHuy")
                {
                    tran.Rollback();
                    TempData["Error"] = "Phiếu đã hủy, không thể thêm dịch vụ!";
                    return RedirectToAction("ChiTiet", new { id = maDatSan });
                }

                var dv = db.DichVus.FirstOrDefault(d => d.MaDichVu == maDichVu && d.DangKinhDoanh == true);
                if (dv == null)
                {
                    tran.Rollback();
                    TempData["Error"] = "Dịch vụ không tồn tại hoặc đã ngừng bán!";
                    return RedirectToAction("ChiTiet", new { id = maDatSan });
                }

                if (soLuong > dv.SoLuongTon)
                {
                    tran.Rollback();
                    TempData["Error"] = $"Dịch vụ '{dv.TenDichVu}' chỉ còn {dv.SoLuongTon} {dv.DonViTinh} trong kho!";
                    return RedirectToAction("ChiTiet", new { id = maDatSan });
                }

                var ctTonTai = don.ChiTietDichVus.FirstOrDefault(c => c.MaDichVu == maDichVu);
                if (ctTonTai != null)
                {
                    ctTonTai.SoLuong += soLuong;
                }
                else
                {
                    db.ChiTietDichVus.Add(new ChiTietDichVu
                    {
                        MaDatSan = don.MaDatSan,
                        MaDichVu = dv.MaDichVu,
                        SoLuong = soLuong,
                        DonGiaLucDat = dv.DonGia
                    });
                }

                dv.SoLuongTon -= soLuong;
                db.SaveChanges();

                var tongTienDichVu = db.ChiTietDichVus
                    .Where(c => c.MaDatSan == don.MaDatSan)
                    .Sum(c => c.SoLuong * c.DonGiaLucDat);

                decimal tongTienMoi = don.GiaSan + tongTienDichVu - don.TienGiam;
                if (tongTienMoi < 0) tongTienMoi = 0;

                don.TongTien = Math.Round(tongTienMoi, 0);
                db.SaveChanges();

                tran.Commit();
                TempData["Success"] = $"Đã xác nhận thêm {soLuong} {dv.DonViTinh} '{dv.TenDichVu}' và cập nhật tổng tiền: {don.TongTien:N0}đ.";
            }
            catch
            {
                tran.Rollback();
                TempData["Error"] = "Có lỗi khi thêm dịch vụ và tính lại tổng tiền!";
            }

            return RedirectToAction("ChiTiet", new { id = maDatSan });
        }

        [HttpPost]
        public IActionResult XoaChiTietDichVu(int maDichVu, int maDatSan)
        {
            if (!LaQuanTri())
            {
                TempData["Error"] = "Bạn không có quyền thực hiện thao tác này!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            using var tran = db.Database.BeginTransaction();
            try
            {
                var don = db.DatSans.FirstOrDefault(d => d.MaDatSan == maDatSan);
                var ct = db.ChiTietDichVus.FirstOrDefault(c => c.MaDichVu == maDichVu && c.MaDatSan == maDatSan);

                if (don != null && ct != null)
                {
                    var dv = db.DichVus.Find(ct.MaDichVu);
                    if (dv != null)
                    {
                        dv.SoLuongTon += ct.SoLuong;
                    }

                    db.ChiTietDichVus.Remove(ct);
                    db.SaveChanges();

                    var tongTienDichVu = db.ChiTietDichVus
                        .Where(c => c.MaDatSan == don.MaDatSan)
                        .Sum(c => c.SoLuong * c.DonGiaLucDat);

                    decimal tongTienMoi = don.GiaSan + tongTienDichVu - don.TienGiam;
                    if (tongTienMoi < 0) tongTienMoi = 0;

                    don.TongTien = Math.Round(tongTienMoi, 0);
                    db.SaveChanges();

                    tran.Commit();
                    TempData["Success"] = $"Đã gỡ dịch vụ, hoàn kho và cập nhật tổng tiền: {don.TongTien:N0}đ.";
                }
                else
                {
                    tran.Rollback();
                }
            }
            catch
            {
                tran.Rollback();
                TempData["Error"] = "Có lỗi khi gỡ dịch vụ!";
            }

            return RedirectToAction("ChiTiet", new { id = maDatSan });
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