using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using DatSanBanh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DatSanBanh.Controllers
{
    [ApiController]
    [Route("api/webhook/sepay")]
    public class SePayWebhookController : ControllerBase
    {
        private readonly QuanLyDatSanBanhContext _db;
        private readonly IConfiguration _config;

        public SePayWebhookController(IConfiguration config)
        {
            _db = new QuanLyDatSanBanhContext();
            _config = config;
        }

        public class SePayWebhookPayload
        {
            [JsonPropertyName("id")]
            public long Id { get; set; }

            [JsonPropertyName("gateway")]
            public string? Gateway { get; set; }

            [JsonPropertyName("transactionDate")]
            public string? TransactionDate { get; set; }

            [JsonPropertyName("accountNumber")]
            public string? AccountNumber { get; set; }

            [JsonPropertyName("transferType")]
            public string? TransferType { get; set; }

            [JsonPropertyName("transferAmount")]
            public decimal TransferAmount { get; set; }

            [JsonPropertyName("content")]
            public string? Content { get; set; }

            [JsonPropertyName("referenceCode")]
            public string? ReferenceCode { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> Receive([FromBody] SePayWebhookPayload? payload)
        {
            string expectedApiKey = _config["SePay:ApiKey"] ?? "";
            if (!string.IsNullOrWhiteSpace(expectedApiKey))
            {
                string authHeader = Request.Headers["Authorization"].ToString();
                string expectedHeader = $"Apikey {expectedApiKey}";

                if (!string.Equals(authHeader.Trim(), expectedHeader, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(authHeader.Trim(), expectedApiKey, StringComparison.OrdinalIgnoreCase))
                {
                    return Unauthorized(new { success = false, message = "Invalid API Key" });
                }
            }

            if (payload == null || payload.TransferAmount <= 0)
            {
                return Ok(new { success = true, message = "Ignored invalid or non-positive amount" });
            }

            if (!string.IsNullOrWhiteSpace(payload.TransferType)
                && !string.Equals(payload.TransferType, "in", StringComparison.OrdinalIgnoreCase))
            {
                return Ok(new { success = true, message = "Ignored outgoing transaction" });
            }

            string content = payload.Content ?? "";
            string txCode = !string.IsNullOrWhiteSpace(payload.ReferenceCode)
                ? payload.ReferenceCode.Trim()
                : (payload.Id > 0 ? $"SEPAY_{payload.Id}" : "");

            if (!string.IsNullOrWhiteSpace(txCode))
            {
                bool daXuLy = await _db.ThanhToans.AsNoTracking()
                    .AnyAsync(t => t.HinhAnhMinhChung == $"sepay:{txCode}");
                if (daXuLy)
                {
                    return Ok(new { success = true, message = "Duplicate transaction ignored" });
                }
            }

            // 1. Gói cố định: CODINH{MaDatSanCoDinh}
            var matchCoDinh = Regex.Match(content, @"CODINH\s*0*(\d+)", RegexOptions.IgnoreCase);
            if (matchCoDinh.Success && int.TryParse(matchCoDinh.Groups[1].Value, out int maCoDinh))
            {
                var phieu = await _db.DatSanCoDinhs
                    .Include(p => p.DatSans)
                    .FirstOrDefaultAsync(p => p.MaDatSanCoDinh == maCoDinh);

                if (phieu != null && phieu.TrangThai != "DaHuy")
                {
                    if (payload.TransferAmount >= phieu.TongTien)
                    {
                        _db.ThanhToans.Add(new ThanhToan
                        {
                            MaDatSan = null,
                            MaDatSanCoDinh = phieu.MaDatSanCoDinh,
                            SoTien = payload.TransferAmount,
                            PhuongThuc = "VietQR",
                            LoaiThanhToan = "TienCoc",
                            TrangThai = "ThanhCong",
                            ThoiGianThanhToan = DateTime.Now,
                            HinhAnhMinhChung = string.IsNullOrWhiteSpace(txCode) ? null : $"sepay:{txCode}"
                        });

                        phieu.TrangThai = "HoanThanh";
                        foreach (var buoi in phieu.DatSans)
                        {
                            if (buoi.TrangThai != "DaHuy")
                            {
                                buoi.TrangThai = "DaCoc";
                            }
                        }

                        await _db.SaveChangesAsync();
                    }
                }

                return Ok(new { success = true });
            }

            // 2. Phiếu đặt sân lẻ: DH{MaDatSan}
            var matchDonLe = Regex.Match(content, @"\bDH\s*0*(\d+)\b", RegexOptions.IgnoreCase);
            if (!matchDonLe.Success)
            {
                matchDonLe = Regex.Match(content, @"DH\s*0*(\d+)", RegexOptions.IgnoreCase);
            }

            if (matchDonLe.Success && int.TryParse(matchDonLe.Groups[1].Value, out int maDatSan))
            {
                var don = await _db.DatSans
                    .Include(d => d.ChiTietDichVus)
                    .FirstOrDefaultAsync(d => d.MaDatSan == maDatSan);

                if (don != null && don.TrangThai != "DaHuy")
                {
                    decimal tienDv = don.ChiTietDichVus?.Sum(x => x.SoLuong * x.DonGiaLucDat) ?? 0m;
                    decimal tongTien = (don.GiaSan - don.TienGiam) + tienDv;
                    if (tongTien < 0) tongTien = 0m;

                    decimal tienCoc = don.TienCoc > 0 ? don.TienCoc : Math.Round(tongTien * 0.3m, 0);

                    var dsThanhToan = await _db.ThanhToans.AsNoTracking()
                        .Where(t => t.MaDatSan == don.MaDatSan)
                        .ToListAsync();

                    bool daCoCocThanhCong = dsThanhToan.Any(t => t.LoaiThanhToan == "TienCoc" && t.TrangThai == "ThanhCong")
                                         || don.TrangThai == "DaXacNhan"
                                         || don.TrangThai == "DaNhanSan"
                                         || don.TrangThai == "HoanThanh";

                    if (!daCoCocThanhCong && payload.TransferAmount >= tienCoc && tienCoc > 0)
                    {
                        _db.ThanhToans.Add(new ThanhToan
                        {
                            MaDatSan = don.MaDatSan,
                            MaDatSanCoDinh = null,
                            SoTien = payload.TransferAmount,
                            PhuongThuc = "VietQR",
                            LoaiThanhToan = "TienCoc",
                            TrangThai = "ThanhCong",
                            ThoiGianThanhToan = DateTime.Now,
                            HinhAnhMinhChung = string.IsNullOrWhiteSpace(txCode) ? null : $"sepay:{txCode}"
                        });

                        don.TienCoc = tienCoc;
                        don.TrangThai = "DaCoc";
                        await _db.SaveChangesAsync();
                    }
                    else
                    {
                        decimal daTraCoc = (daCoCocThanhCong || don.TrangThai == "DaCoc") ? tienCoc : 0m;
                        decimal daTraConLai = dsThanhToan
                            .Where(t => t.LoaiThanhToan != "TienCoc" && t.TrangThai == "ThanhCong")
                            .Sum(t => t.SoTien);

                        decimal conLai = tongTien - daTraCoc - daTraConLai;
                        if (conLai > 0 && payload.TransferAmount >= conLai)
                        {
                            _db.ThanhToans.Add(new ThanhToan
                            {
                                MaDatSan = don.MaDatSan,
                                MaDatSanCoDinh = null,
                                SoTien = payload.TransferAmount,
                                PhuongThuc = "VietQR",
                                LoaiThanhToan = "ConLai",
                                TrangThai = "ThanhCong",
                                ThoiGianThanhToan = DateTime.Now,
                                HinhAnhMinhChung = string.IsNullOrWhiteSpace(txCode) ? null : $"sepay:{txCode}"
                            });

                            don.TrangThai = "HoanThanh";
                            await _db.SaveChangesAsync();
                        }
                    }
                }
            }

            return Ok(new { success = true });
        }
    }
}