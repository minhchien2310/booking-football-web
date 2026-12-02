using System;
using System.Collections.Generic;

namespace DatSanBanh.Models
{
    public partial class DatSan
    {
        public DatSan()
        {
            ChiTietDichVu = new HashSet<ChiTietDichVu>();
            
        }

        public int MaDatSan { get; set; }
        public int MaNguoiDung { get; set; }
        public int? MaSan { get; set; }
        public int? MaDatSanCoDinh { get; set; }
        public int? MaVoucher { get; set; }
        public DateTime? NgayDat { get; set; }
        public TimeSpan?GioBatDau { get; set; }
        public TimeSpan?GioKetThuc { get; set; }
        public decimal GiaSan { get; set; }
        public decimal TienGiam { get; set; }
        public decimal TongTien { get; set; }
        public decimal TienCoc { get; set; }
        public string TrangThai { get; set; } = null!;
        public DateTime? HanGiuCho { get; set; }
        public string? GhiChu { get; set; }
        public DateTime NgayTao { get; set; }

        public string KhungGioText => (GioBatDau.HasValue && GioKetThuc.HasValue)
           ? $"{GioBatDau.Value:hh\\:mm} – {GioKetThuc.Value:hh\\:mm}"
           : "";

        public virtual DatSanCoDinh? MaDatSanCoDinhNavigation { get; set; }
        public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;
        public virtual SanBong MaSanNavigation { get; set; } = null!;
        public virtual MaGiamGia? MaVoucherNavigation { get; set; }
        public virtual DanhGia DanhGia { get; set; } = null!;
        public virtual ThanhToan? ThanhToan { get; set; }
        public virtual ICollection<ChiTietDichVu> ChiTietDichVu { get; set; }
    }
}
