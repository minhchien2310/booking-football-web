using System;
using System.Collections.Generic;

namespace DatSanBanh.Models
{
    public partial class DangNhapMangXaHoi
    {
        public int MaDangNhapXh { get; set; }
        public int MaNguoiDung { get; set; }
        public string NhaCungCap { get; set; } = null!;
        public string MaDinhDanh { get; set; } = null!;
        public string? Email { get; set; }
        public string? AnhDaiDien { get; set; }
        public DateTime NgayTao { get; set; }

        public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;
    }
}
