using System;
using System.Collections.Generic;

namespace DatSanBanh.Models
{
    public partial class CauHinhHoatDong
    {
        public int MaCauHinh { get; set; }
        public TimeSpan?GioMoCua { get; set; }
        public TimeSpan?GioDongCua { get; set; }
        public int BuocPhut { get; set; }
        public int ThoiLuongToiThieuPhut { get; set; }
    }
}
