using System;
using System.Collections.Generic;

namespace DatSanBanh.Models
{
    public partial class VwCongNoDatSan
    {
        public int MaDatSan { get; set; }
        public int MaNguoiDung { get; set; }
        public string HoTen { get; set; } = null!;
        public string? SoDienThoai { get; set; }
        public int MaSan { get; set; }
        public string TenSan { get; set; } = null!;
        public DateTime? NgayDat { get; set; }
        public TimeSpan? GioBatDau { get; set; }
        public TimeSpan? GioKetThuc { get; set; }
        public string TrangThaiDon { get; set; } = null!;
        public decimal TienSan { get; set; }
        public decimal TienDichVu { get; set; }
        public decimal? CanThu { get; set; }
        public decimal DaThu { get; set; }
        public decimal DangChoQr { get; set; }
        public decimal? ConThieu { get; set; }
        public string TinhTrangThanhToan { get; set; } = null!;
    }
}
