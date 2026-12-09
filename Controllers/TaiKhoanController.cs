using DatSanBanh.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace DatSanBanh.Controllers
{
    public class TaiKhoanController : Controller
    {
        private readonly QuanLyDatSanBanhContext db;
        private readonly IConfiguration _config;

        public TaiKhoanController(QuanLyDatSanBanhContext context, IConfiguration config)
        {
            db = context;
            _config = config;
        }

        // ================= 1. ĐĂNG KÝ =================
        [HttpGet]
        public IActionResult DangKy()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DangKy(NguoiDung nd, string XacNhanMatKhau)
        {
            nd.VaiTro = "KhachHang";
            nd.TrangThaiHoatDong = true;
            nd.NgayTao = DateTime.Now;
            ModelState.Remove(nameof(nd.VaiTro));

            if (ModelState.IsValid)
            {
                if (nd.MatKhau != XacNhanMatKhau)
                {
                    ModelState.AddModelError("", "Mật khẩu nhập lại không khớp!");
                    return View(nd);
                }

                NguoiDung? ktEmail = db.NguoiDungs.FirstOrDefault(x => x.Email == nd.Email);
                if (ktEmail != null)
                {
                    ModelState.AddModelError("", "Email này đã được sử dụng!");
                    return View(nd);
                }

                NguoiDung? ktSDT = db.NguoiDungs.FirstOrDefault(x => x.SoDienThoai == nd.SoDienThoai);
                if (ktSDT != null)
                {
                    ModelState.AddModelError("", "Số điện thoại này đã được đăng ký!");
                    return View(nd);
                }

                db.NguoiDungs.Add(nd);
                db.SaveChanges();

                TempData["DangKyThanhCong"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
                return RedirectToAction(nameof(DangNhap));
            }
            return View(nd);
        }

        // ================= 2. ĐĂNG NHẬP =================
        [HttpGet]
        public IActionResult DangNhap()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DangNhap(string Email, string MatKhau)
        {
            NguoiDung? nd = db.NguoiDungs.FirstOrDefault(x => x.Email == Email && x.MatKhau == MatKhau);

            if (nd == null)
            {
                ViewBag.LoiDangNhap = "Bạn nhập Email hoặc Mật khẩu bị sai!";
                return View();
            }

            if (nd.TrangThaiHoatDong == false)
            {
                ViewBag.LoiDangNhap = "Tài khoản của bạn đã bị khóa!";
                return View();
            }

            LuuSession(nd);

            if (nd.VaiTro == "QuanTri" || nd.VaiTro == "NhanVien")
            {
                return RedirectToAction("Index", "Home");
            }

            return RedirectToAction("Index", "Home");
        }

        // ================= 3. ĐĂNG XUẤT =================
        public IActionResult DangXuat()
        {
            HttpContext.Session.Remove("NguoiDung");
            return RedirectToAction("Index", "Home");
        }

        // ================= 4. ĐĂNG NHẬP / ĐĂNG KÝ BẰNG GOOGLE, FACEBOOK =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DangNhapNgoai(string provider)
        {
            if (provider != "Google" && provider != "Facebook") return BadRequest();

            AuthenticationProperties props = new AuthenticationProperties
            {
                RedirectUri = Url.Action(nameof(DangNhapNgoaiCallback), "TaiKhoan")
            };
            props.Items["NhaCungCap"] = provider;
            return Challenge(props, provider);
        }

        [HttpGet]
        public async Task<IActionResult> DangNhapNgoaiCallback()
        {
            AuthenticateResult ext = await HttpContext.AuthenticateAsync("External");
            if (!ext.Succeeded || ext.Principal == null || ext.Properties == null)
            {
                return LoiDangNhapNgoai("Đăng nhập không thành công, vui lòng thử lại.");
            }

            ClaimsPrincipal p = ext.Principal;
            ext.Properties.Items.TryGetValue("NhaCungCap", out string? nhaCungCap);
            string? maDinhDanh = p.FindFirstValue(ClaimTypes.NameIdentifier);
            string? email = p.FindFirstValue(ClaimTypes.Email);
            string hoTen = p.FindFirstValue(ClaimTypes.Name) ?? email ?? "Khách hàng";
            string? anh = p.FindFirstValue("urn:google:picture");

            await HttpContext.SignOutAsync("External");

            if ((nhaCungCap != "Google" && nhaCungCap != "Facebook") || string.IsNullOrEmpty(maDinhDanh))
            {
                return LoiDangNhapNgoai("Không đọc được thông tin tài khoản từ Google/Facebook.");
            }

            bool emailDaXacMinh = nhaCungCap == "Facebook"
                || string.Equals(p.FindFirstValue("email_verified"), "true", StringComparison.OrdinalIgnoreCase);
            if (!emailDaXacMinh) email = null;

            if (hoTen.Length > 100) hoTen = hoTen.Substring(0, 100);

            NguoiDung? nd = null;
            try
            {
                using (var tran = db.Database.BeginTransaction())
                {
                    DangNhapMangXaHoi? lienKet = db.DangNhapMangXaHois
                        .FirstOrDefault(x => x.NhaCungCap == nhaCungCap && x.MaDinhDanh == maDinhDanh);

                    if (lienKet != null)
                    {
                        nd = db.NguoiDungs.FirstOrDefault(x => x.MaNguoiDung == lienKet.MaNguoiDung);
                        if (nd == null) return LoiDangNhapNgoai("Không tìm thấy tài khoản liên kết.");
                        if (nd.TrangThaiHoatDong == false) return LoiDangNhapNgoai("Tài khoản của bạn đã bị khóa!");
                    }
                    else
                    {
                        nd = email == null ? null : db.NguoiDungs.FirstOrDefault(x => x.Email == email);

                        if (nd != null)
                        {
                            if (nd.TrangThaiHoatDong == false) return LoiDangNhapNgoai("Tài khoản của bạn đã bị khóa!");
                            nd.MatKhau = null;
                        }
                        else
                        {
                            nd = new NguoiDung
                            {
                                HoTen = hoTen,
                                Email = email,
                                SoDienThoai = null,
                                MatKhau = null,
                                VaiTro = "KhachHang",
                                TrangThaiHoatDong = true,
                                NgayTao = DateTime.Now
                            };
                            db.NguoiDungs.Add(nd);
                            db.SaveChanges();
                        }

                        db.DangNhapMangXaHois.Add(new DangNhapMangXaHoi
                        {
                            MaNguoiDung = nd.MaNguoiDung,
                            NhaCungCap = nhaCungCap,
                            MaDinhDanh = maDinhDanh,
                            Email = email,
                            AnhDaiDien = anh,
                            NgayTao = DateTime.Now
                        });
                        db.SaveChanges();
                    }

                    tran.Commit();
                }
            }
            catch (DbUpdateException)
            {
                return LoiDangNhapNgoai("Không thể hoàn tất đăng nhập, vui lòng thử lại.");
            }

            LuuSession(nd);
            return RedirectToAction("Index", "Home");
        }

        // ================= 5. BỔ SUNG SỐ ĐIỆN THOẠI (khi đặt sân chưa có SĐT) =================
        [HttpGet]
        public IActionResult CapNhatSoDienThoai(string? returnUrl = null)
        {
            if (LayNguoiDungDangNhap() == null) return RedirectToAction(nameof(DangNhap));
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CapNhatSoDienThoai(string SoDienThoai, string? returnUrl = null)
        {
            NguoiDung? dangNhap = LayNguoiDungDangNhap();
            if (dangNhap == null) return RedirectToAction(nameof(DangNhap));

            SoDienThoai = (SoDienThoai ?? "").Trim();
            if (!Regex.IsMatch(SoDienThoai, @"^0\d{9}$"))
            {
                ViewBag.Loi = "Số điện thoại phải gồm 10 chữ số, bắt đầu bằng 0.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            if (db.NguoiDungs.Any(x => x.SoDienThoai == SoDienThoai && x.MaNguoiDung != dangNhap.MaNguoiDung))
            {
                ViewBag.Loi = "Số điện thoại này đã được dùng cho tài khoản khác!";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            NguoiDung? nd = db.NguoiDungs.FirstOrDefault(x => x.MaNguoiDung == dangNhap.MaNguoiDung);
            if (nd == null) return RedirectToAction(nameof(DangNhap));

            nd.SoDienThoai = SoDienThoai;
            db.SaveChanges();
            LuuSession(nd);

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        // ================= 6. QUÊN MẬT KHẨU & KHÔI PHỤC BẰNG OTP QUA GMAIL =================
        [HttpGet]
        public IActionResult QuenMatKhau()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuenMatKhau(string Email)
        {
            Email = (Email ?? "").Trim();
            if (string.IsNullOrEmpty(Email))
            {
                ViewBag.Loi = "Vui lòng nhập email đã đăng ký!";
                return View();
            }

            NguoiDung? nd = db.NguoiDungs.FirstOrDefault(x => x.Email == Email);
            if (nd == null)
            {
                ViewBag.Loi = "Không tìm thấy tài khoản nào với email này!";
                return View();
            }

            if (nd.TrangThaiHoatDong == false)
            {
                ViewBag.Loi = "Tài khoản này đã bị khóa!";
                return View();
            }

            var otpCu = db.KhoiPhucMatKhaus
                .Where(k => k.MaNguoiDung == nd.MaNguoiDung && !k.DaSuDung)
                .ToList();
            foreach (var item in otpCu)
            {
                item.DaSuDung = true;
            }

            string maOtp = Random.Shared.Next(100000, 999999).ToString();
            var khoiPhuc = new KhoiPhucMatKhau
            {
                MaNguoiDung = nd.MaNguoiDung,
                MaOtp = maOtp,
                ThoiGianHetHan = DateTime.Now.AddMinutes(5),
                DaSuDung = false,
                NgayTao = DateTime.Now
            };

            db.KhoiPhucMatKhaus.Add(khoiPhuc);
            db.SaveChanges();

            bool daGuiMail = await GuiEmailOtpAsync(Email, nd.HoTen ?? "Quý khách", maOtp);
            if (!daGuiMail)
            {
                ViewBag.Loi = "Không thể gửi email OTP lúc này. Vui lòng kiểm tra cấu hình EmailSettings hoặc thử lại!";
                return View();
            }

            TempData["ThongBaoOtp"] = $"Mã OTP 6 số đã được gửi tới {Email}. Vui lòng mở hộp thư (hoặc mục Thư rác/Spam).";
            return RedirectToAction(nameof(XacNhanOtp), new { email = Email });
        }

        [HttpGet]
        public IActionResult XacNhanOtp(string? email)
        {
            ViewBag.Email = email ?? "";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult XacNhanOtp(string Email, string MaOtp)
        {
            Email = (Email ?? "").Trim();
            MaOtp = (MaOtp ?? "").Trim();
            ViewBag.Email = Email;

            NguoiDung? nd = db.NguoiDungs.FirstOrDefault(x => x.Email == Email);
            if (nd == null)
            {
                ViewBag.Loi = "Email không hợp lệ!";
                return View();
            }

            var banGhiOtp = db.KhoiPhucMatKhaus
                .Where(k => k.MaNguoiDung == nd.MaNguoiDung && k.MaOtp == MaOtp && !k.DaSuDung)
                .OrderByDescending(k => k.NgayTao)
                .FirstOrDefault();

            if (banGhiOtp == null)
            {
                ViewBag.Loi = "Mã OTP không đúng hoặc đã được sử dụng!";
                return View();
            }

            if (banGhiOtp.ThoiGianHetHan < DateTime.Now)
            {
                banGhiOtp.DaSuDung = true;
                db.SaveChanges();
                ViewBag.Loi = "Mã OTP đã hết hạn! Vui lòng yêu cầu mã mới.";
                return View();
            }

            HttpContext.Session.SetInt32("KhoiPhuc_MaKhoiPhuc", banGhiOtp.MaKhoiPhuc);
            HttpContext.Session.SetInt32("KhoiPhuc_MaNguoiDung", nd.MaNguoiDung);

            return RedirectToAction(nameof(DatLaiMatKhau));
        }

        [HttpGet]
        public IActionResult DatLaiMatKhau()
        {
            if (HttpContext.Session.GetInt32("KhoiPhuc_MaNguoiDung") == null)
            {
                return RedirectToAction(nameof(QuenMatKhau));
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DatLaiMatKhau(string MatKhauMoi, string XacNhanMatKhau)
        {
            int? maNd = HttpContext.Session.GetInt32("KhoiPhuc_MaNguoiDung");
            int? maKp = HttpContext.Session.GetInt32("KhoiPhuc_MaKhoiPhuc");

            if (maNd == null || maKp == null)
            {
                return RedirectToAction(nameof(QuenMatKhau));
            }

            MatKhauMoi = MatKhauMoi ?? "";
            if (MatKhauMoi.Length < 6)
            {
                ViewBag.Loi = "Mật khẩu mới phải có tối thiểu 6 ký tự!";
                return View();
            }

            if (MatKhauMoi != XacNhanMatKhau)
            {
                ViewBag.Loi = "Mật khẩu xác nhận không khớp!";
                return View();
            }

            NguoiDung? nd = db.NguoiDungs.FirstOrDefault(x => x.MaNguoiDung == maNd.Value);
            var banGhiOtp = db.KhoiPhucMatKhaus.FirstOrDefault(k => k.MaKhoiPhuc == maKp.Value && !k.DaSuDung);

            if (nd == null || banGhiOtp == null || banGhiOtp.ThoiGianHetHan < DateTime.Now)
            {
                HttpContext.Session.Remove("KhoiPhuc_MaNguoiDung");
                HttpContext.Session.Remove("KhoiPhuc_MaKhoiPhuc");
                TempData["LoiDangNhapNgoai"] = "Phiên khôi phục mật khẩu đã hết hạn, vui lòng thử lại.";
                return RedirectToAction(nameof(QuenMatKhau));
            }

            nd.MatKhau = MatKhauMoi;
            banGhiOtp.DaSuDung = true;
            db.SaveChanges();

            HttpContext.Session.Remove("KhoiPhuc_MaNguoiDung");
            HttpContext.Session.Remove("KhoiPhuc_MaKhoiPhuc");

            TempData["DangKyThanhCong"] = "Khôi phục mật khẩu thành công! Bạn có thể đăng nhập bằng mật khẩu mới.";
            return RedirectToAction(nameof(DangNhap));
        }

        // ================= 7. THÔNG TIN CÁ NHÂN =================
        [HttpGet]
        public IActionResult ThongTinCaNhan()
        {
            NguoiDung? dangNhap = LayNguoiDungDangNhap();
            if (dangNhap == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem thông tin cá nhân!";
                return RedirectToAction(nameof(DangNhap));
            }

            NguoiDung? nd = db.NguoiDungs.FirstOrDefault(x => x.MaNguoiDung == dangNhap.MaNguoiDung);
            if (nd == null) return RedirectToAction(nameof(DangNhap));

            return View(nd);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ThongTinCaNhan(string HoTen, string? SoDienThoai)
        {
            NguoiDung? dangNhap = LayNguoiDungDangNhap();
            if (dangNhap == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để cập nhật thông tin!";
                return RedirectToAction(nameof(DangNhap));
            }

            NguoiDung? nd = db.NguoiDungs.FirstOrDefault(x => x.MaNguoiDung == dangNhap.MaNguoiDung);
            if (nd == null) return RedirectToAction(nameof(DangNhap));

            string hoTenMoi = (HoTen ?? "").Trim();
            if (string.IsNullOrEmpty(hoTenMoi))
            {
                ViewBag.Loi = "Vui lòng nhập họ và tên!";
                return View(nd);
            }

            string sdtMoi = (SoDienThoai ?? "").Trim();
            if (!string.IsNullOrEmpty(sdtMoi))
            {
                if (!Regex.IsMatch(sdtMoi, @"^0\d{9}$"))
                {
                    ViewBag.Loi = "Số điện thoại phải gồm 10 chữ số, bắt đầu bằng 0.";
                    return View(nd);
                }

                if (db.NguoiDungs.Any(x => x.SoDienThoai == sdtMoi && x.MaNguoiDung != nd.MaNguoiDung))
                {
                    ViewBag.Loi = "Số điện thoại này đã được dùng cho tài khoản khác!";
                    return View(nd);
                }
            }

            nd.HoTen = hoTenMoi.Length > 100 ? hoTenMoi.Substring(0, 100) : hoTenMoi;
            nd.SoDienThoai = string.IsNullOrEmpty(sdtMoi) ? null : sdtMoi;

            db.SaveChanges();
            LuuSession(nd);

            TempData["Success"] = "Đã cập nhật thông tin cá nhân thành công!";
            return RedirectToAction(nameof(ThongTinCaNhan));
        }

        // ================= 8. ĐỔI MẬT KHẨU =================
        [HttpGet]
        public IActionResult DoiMatKhau()
        {
            if (LayNguoiDungDangNhap() == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để đổi mật khẩu!";
                return RedirectToAction(nameof(DangNhap));
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DoiMatKhau(string MatKhauHienTai, string MatKhauMoi, string XacNhanMatKhau)
        {
            NguoiDung? dangNhap = LayNguoiDungDangNhap();
            if (dangNhap == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để đổi mật khẩu!";
                return RedirectToAction(nameof(DangNhap));
            }

            NguoiDung? nd = db.NguoiDungs.FirstOrDefault(x => x.MaNguoiDung == dangNhap.MaNguoiDung);
            if (nd == null) return RedirectToAction(nameof(DangNhap));

            if (string.IsNullOrEmpty(MatKhauHienTai) || string.IsNullOrEmpty(MatKhauMoi) || string.IsNullOrEmpty(XacNhanMatKhau))
            {
                ViewBag.Loi = "Vui lòng nhập đầy đủ mật khẩu hiện tại, mật khẩu mới và xác nhận mật khẩu!";
                return View();
            }

            if (string.IsNullOrEmpty(nd.MatKhau))
            {
                ViewBag.Loi = "Tài khoản đăng nhập mạng xã hội chưa có mật khẩu hiện tại. Bạn có thể dùng chức năng Quên mật khẩu để đặt mật khẩu mới!";
                return View();
            }

            if (nd.MatKhau != MatKhauHienTai)
            {
                ViewBag.Loi = "Mật khẩu hiện tại không chính xác!";
                return View();
            }

            if (MatKhauMoi.Length < 6)
            {
                ViewBag.Loi = "Mật khẩu mới phải có tối thiểu 6 ký tự!";
                return View();
            }

            if (MatKhauMoi != XacNhanMatKhau)
            {
                ViewBag.Loi = "Xác nhận mật khẩu mới không khớp!";
                return View();
            }

            nd.MatKhau = MatKhauMoi;
            db.SaveChanges();
            LuuSession(nd);

            TempData["Success"] = "Đổi mật khẩu thành công!";
            return RedirectToAction(nameof(DoiMatKhau));
        }

        // ================= HÀM PHỤ =================
        private async Task<bool> GuiEmailOtpAsync(string toEmail, string hoTen, string maOtp)
        {
            try
            {
                string senderEmail = _config["EmailSettings:SenderEmail"] ?? "";
                string senderName = _config["EmailSettings:SenderName"] ?? "Sân Bóng Hoàng Chiến";
                string appPassword = _config["EmailSettings:AppPassword"] ?? "";
                string smtpServer = _config["EmailSettings:SmtpServer"] ?? "smtp.gmail.com";
                int smtpPort = int.TryParse(_config["EmailSettings:SmtpPort"], out int p) ? p : 587;

                using var message = new MailMessage();
                message.From = new MailAddress(senderEmail, senderName);
                message.To.Add(new MailAddress(toEmail));
                message.Subject = $"[Sân Bóng Hoàng Chiến] Mã OTP khôi phục mật khẩu: {maOtp}";
                message.IsBodyHtml = true;
                message.Body = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 500px; margin: auto; border: 1px solid #e0e0e0; border-radius: 10px; padding: 20px;'>
                        <h2 style='color: #198754; margin-top: 0;'>SÂN BÓNG HOÀNG CHIẾN</h2>
                        <p>Xin chào <strong>{WebUtility.HtmlEncode(hoTen)}</strong>,</p>
                        <p>Bạn vừa yêu cầu khôi phục mật khẩu tài khoản. Mã xác nhận (OTP) của bạn là:</p>
                        <div style='background: #f1f8f4; border: 1px dashed #198754; padding: 14px; text-align: center; font-size: 28px; font-weight: bold; letter-spacing: 6px; color: #102a1d; border-radius: 8px; margin: 16px 0;'>
                            {maOtp}
                        </div>
                        <p style='color: #6c757d; font-size: 13px;'>Mã có hiệu lực trong vòng <strong>5 phút</strong>. Tuyệt đối không chia sẻ mã này cho người khác.</p>
                    </div>";

                using var client = new SmtpClient(smtpServer, smtpPort);
                client.EnableSsl = true;
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(senderEmail, appPassword);

                await client.SendMailAsync(message);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private IActionResult LoiDangNhapNgoai(string thongBao)
        {
            TempData["LoiDangNhapNgoai"] = thongBao;
            return RedirectToAction(nameof(DangNhap));
        }

        private void LuuSession(NguoiDung nd)
        {
            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore
            };
            HttpContext.Session.SetString("NguoiDung", JsonConvert.SerializeObject(nd, settings));
        }

        private NguoiDung? LayNguoiDungDangNhap()
        {
            string? json = HttpContext.Session.GetString("NguoiDung");
            return json == null ? null : JsonConvert.DeserializeObject<NguoiDung>(json);
        }
    }
}