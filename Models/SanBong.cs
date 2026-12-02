using System;
using System.Collections.Generic;

namespace DatSanBanh.Models
{
    public partial class SanBong
    {
        public SanBong()
        {
            DanhGia = new HashSet<DanhGia>();
            DatSan = new HashSet<DatSan>();
            DatSanCoDinh = new HashSet<DatSanCoDinh>();
            MaSanCha = new HashSet<SanBong>();
            MaSanCon = new HashSet<SanBong>();
        }

        public int MaSan { get; set; }
        public string TenSan { get; set; } = null!;
        public int LoaiSan { get; set; }
        public string? MoTa { get; set; }
        public string? HinhAnh { get; set; }
        public bool LaSanGop { get; set; }
        public string TrangThai { get; set; } = null!;

        public virtual ICollection<DanhGia> DanhGia { get; set; }
        public virtual ICollection<DatSan> DatSan { get; set; }
        public virtual ICollection<DatSanCoDinh> DatSanCoDinh { get; set; }

        public virtual ICollection<SanBong> MaSanCha { get; set; }
        public virtual ICollection<SanBong> MaSanCon { get; set; }
    }
}
