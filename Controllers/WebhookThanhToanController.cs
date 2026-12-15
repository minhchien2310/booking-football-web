using System.Text.RegularExpressions;
using DatSanBanh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DatSanBanh.Controllers
{
    [Route("api/webhook")]
    [ApiController]
    public class WebhookThanhToanController : ControllerBase
    {
        private readonly QuanLyDatSanBanhContext db;
        private readonly IConfiguration _config;

        public WebhookThanhToanController(QuanLyDatSanBanhContext context, IConfiguration config)
        {
            db = context;
            _config = config;
        }

        public class BienDongSoDuRequest
        {
            public string? id { get; set; }
            public string? gateway { get; set; }
            public string? transactionDate { get; set; }
            public string? accountNumber { get; set; }
            public decimal transferAmount { get; set; }
            public string? content { get; set; }
            public string? referenceCode { get; set; }
        }

        [HttpPost("thanh-toan")]
        public async Task<IActionResult> NhanBienDongSoDu([FromBody] BienDongSoDuRequest? payload)
        {
            string expectedKey = _config["Webhook:ApiKey"] ?? "";
            if (!string.IsNullOrEmpty(expectedKey))
            {
                string authHeader = Request.Headers["Authorization"].ToString();
                string apiKeyHeader = Request.Headers["X-Api-Key"].ToString();

                bool hopLe = apiKeyHeader == expectedKey
                             || authHeader.Equals($"Apikey {expectedKey}", StringComparison.OrdinalIgnoreCase)
                             || authHeader.Equals($"Bearer {expectedKey}", StringComparison.OrdinalIgnoreCase);

                if (!hopLe)
                {
                    return Unauthorized(new { ok = false, message = "Sai API Key webhook." });
                }
            }

            if (payload == null || string.IsNullOrWhiteSpace(payload.content))
            {
                return BadRequest(new { ok = false, message = "Dữ liệu webhook không hợp lệ." });
            }

            var match = Regex.Match(payload.content.ToUpperInvariant(), @"COC\s*SAN\s*(\d+)");
            if (!match.Success || !int.TryParse(match.Groups[1].Value, out int maDatSan))
            {
                return Ok(new { ok = true, message = "Không khớp cú pháp mã phiếu COC SAN <id>." });
            }

            string maGd = (payload.referenceCode ?? payload.id ?? "").Trim();
            if (!string.IsNullOrEmpty(maGd))
            {
                bool daXuLyMaGd = await db.ThanhToans
                    .AnyAsync(t => t.TrangThai == "ThanhCong" && t.MaGiaoDich == maGd);
                if (daXuLyMaGd)
                {
                    return Ok(new { ok = true, message = "Giao dịch đã được ghi nhận trước đó." });
                }
            }

            var don = await db.DatSans.FirstOrDefaultAsync(d => d.MaDatSan == maDatSan);
            if (don == null)
            {
                return NotFound(new { ok = false, message = $"Không tìm thấy phiếu #{maDatSan}." });
            }

            if (don.TrangThai == "DaHuy")
            {
                return Ok(new { ok = true, message = "Phiếu đã hủy, bỏ qua." });
            }

            decimal tienCocCanTra = don.TienCoc > 0
                ? don.TienCoc
                : Math.Round(don.TongTien * 0.3m, 0);

            if (payload.transferAmount < tienCocCanTra)
            {
                db.ThanhToans.Add(new ThanhToan
                {
                    MaDatSan = don.MaDatSan,
                    SoTien = payload.transferAmount,
                    PhuongThuc = payload.gateway ?? "BankWebhook",
                    LoaiThanhToan = "TienCoc",
                    MaGiaoDich = string.IsNullOrEmpty(maGd) ? null : maGd,
                    TrangThai = "ThatBai",
                    ThoiGianThanhToan = DateTime.Now
                });
                await db.SaveChangesAsync();

                return Ok(new { ok = false, message = "Số tiền chuyển chưa đủ tiền cọc." });
            }

            don.TienCoc = tienCocCanTra;
            if (don.TrangThai == "ChoThanhToan")
            {
                don.TrangThai = "DaCoc";
            }

            db.ThanhToans.Add(new ThanhToan
            {
                MaDatSan = don.MaDatSan,
                SoTien = payload.transferAmount,
                PhuongThuc = payload.gateway ?? "BankWebhook",
                LoaiThanhToan = "TienCoc",
                MaGiaoDich = string.IsNullOrEmpty(maGd) ? null : maGd,
                TrangThai = "ThanhCong",
                ThoiGianThanhToan = DateTime.Now
            });

            await db.SaveChangesAsync();
            return Ok(new { ok = true, message = $"Đã xác nhận cọc thành công cho phiếu #{maDatSan}." });
        }
    }
}