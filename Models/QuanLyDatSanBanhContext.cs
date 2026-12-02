using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DatSanBanh.Models
{
    public partial class QuanLyDatSanBanhContext : DbContext
    {
        public QuanLyDatSanBanhContext()
        {
        }

        public QuanLyDatSanBanhContext(DbContextOptions<QuanLyDatSanBanhContext> options)
            : base(options)
        {
        }

        public virtual DbSet<BangGia> BangGias { get; set; } = null!;
        public virtual DbSet<CauHinhHoatDong> CauHinhHoatDongs { get; set; } = null!;
        public virtual DbSet<ChiTietDichVu> ChiTietDichVus { get; set; } = null!;
        public virtual DbSet<DangNhapMangXaHoi> DangNhapMangXaHois { get; set; } = null!;
        public virtual DbSet<DanhGia> DanhGias { get; set; } = null!;
        public virtual DbSet<DatSan> DatSans { get; set; } = null!;
        public virtual DbSet<DatSanCoDinh> DatSanCoDinhs { get; set; } = null!;
        public virtual DbSet<DichVu> DichVus { get; set; } = null!;
        public virtual DbSet<KhoiPhucMatKhau> KhoiPhucMatKhaus { get; set; } = null!;
        public virtual DbSet<MaGiamGia> MaGiamGias { get; set; } = null!;
        public virtual DbSet<NguoiDung> NguoiDungs { get; set; } = null!;
        public virtual DbSet<SanBong> SanBongs { get; set; } = null!;
        public virtual DbSet<ThanhToan> ThanhToans { get; set; } = null!;
        public virtual DbSet<ThongBao> ThongBaos { get; set; } = null!;
        public virtual DbSet<VwCongNoDatSan> VwCongNoDatSans { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                IConfigurationRoot configuration = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: true)
                    .AddEnvironmentVariables()
                    .Build();

                var connectionString = configuration.GetConnectionString("DefaultConnection")
                    ?? "Server=localhost;Database=QuanLyDatSanBanh;Trusted_Connection=True;TrustServerCertificate=True;";

                optionsBuilder.UseSqlServer(connectionString);
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BangGia>(entity =>
            {
                entity.ToTable("BangGia");

                entity.HasKey(e => e.MaBangGia)
                    .HasName("PK__BangGia__5DAC5A6897C1AF86");

                entity.Property(e => e.GiaMoiGio).HasColumnType("decimal(12, 0)");
            });

            modelBuilder.Entity<CauHinhHoatDong>(entity =>
            {
                entity.ToTable("CauHinhHoatDong");
                entity.HasKey(e => e.MaCauHinh)
                    .HasName("PK__CauHinhH__F0685B7DD88B6A45");

                entity.ToTable("CauHinhHoatDong");

                entity.Property(e => e.MaCauHinh).ValueGeneratedNever();

                entity.Property(e => e.BuocPhut).HasDefaultValueSql("((15))");

                entity.Property(e => e.GioDongCua).HasDefaultValueSql("('23:59:59.9999999')");

                entity.Property(e => e.GioMoCua).HasDefaultValueSql("('06:00')");

                entity.Property(e => e.ThoiLuongToiThieuPhut).HasDefaultValueSql("((60))");
            });

            modelBuilder.Entity<ChiTietDichVu>(entity =>
            {
                entity.ToTable("ChiTietDichVu");
                entity.HasKey(e => new { e.MaDatSan, e.MaDichVu })
                    .HasName("PK__ChiTietD__9873AF3B9FEF5BD7");

                entity.ToTable("ChiTietDichVu");

                entity.Property(e => e.DonGiaLucDat).HasColumnType("decimal(12, 0)");

                entity.HasOne(d => d.MaDatSanNavigation)
                    .WithMany(p => p.ChiTietDichVus)
                    .HasForeignKey(d => d.MaDatSan)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__ChiTietDi__MaDat__04E4BC85");

                entity.HasOne(d => d.MaDichVuNavigation)
                    .WithMany(p => p.ChiTietDichVus)
                    .HasForeignKey(d => d.MaDichVu)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__ChiTietDi__MaDic__05D8E0BE");
            });

            modelBuilder.Entity<DangNhapMangXaHoi>(entity =>
            {
                entity.ToTable("DangNhapMangXaHoi");
                entity.HasKey(e => e.MaDangNhapXh)
                    .HasName("PK__DangNhap__F7A7956ACFE9CC93");

                entity.ToTable("DangNhapMangXaHoi");

                entity.HasIndex(e => new { e.MaNguoiDung, e.NhaCungCap }, "UQ_XH_NguoiDung_NhaCungCap")
                    .IsUnique();

                entity.HasIndex(e => new { e.NhaCungCap, e.MaDinhDanh }, "UQ_XH_NhaCungCap_MaDinhDanh")
                    .IsUnique();

                entity.Property(e => e.MaDangNhapXh).HasColumnName("MaDangNhapXH");

                entity.Property(e => e.AnhDaiDien)
                    .HasMaxLength(500)
                    .IsUnicode(false);

                entity.Property(e => e.Email)
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.MaDinhDanh)
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

                entity.Property(e => e.NhaCungCap)
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.HasOne(d => d.MaNguoiDungNavigation)
                    .WithMany(p => p.DangNhapMangXaHois)
                    .HasForeignKey(d => d.MaNguoiDung)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__DangNhapM__MaNgu__52593CB8");
            });

            modelBuilder.Entity<DanhGia>(entity =>
            {
                entity.ToTable("DanhGia");
                entity.HasKey(e => e.MaDanhGia)
                    .HasName("PK__DanhGia__AA9515BF2ABEEA9F");

                entity.HasIndex(e => e.MaDatSan, "UQ__DanhGia__747DC2D2ECC2B7B6")
                    .IsUnique();

                entity.Property(e => e.BinhLuan).HasMaxLength(500);

                entity.Property(e => e.NgayDanhGia).HasDefaultValueSql("(getdate())");

                entity.HasOne(d => d.MaDatSanNavigation)
                    .WithOne(p => p.DanhGium)
                    .HasForeignKey<DanhGia>(d => d.MaDatSan)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__DanhGia__MaDatSa__14270015");

                entity.HasOne(d => d.MaNguoiDungNavigation)
                    .WithMany(p => p.DanhGia)
                    .HasForeignKey(d => d.MaNguoiDung)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__DanhGia__MaNguoi__151B244E");

                entity.HasOne(d => d.MaSanNavigation)
                    .WithMany(p => p.DanhGia)
                    .HasForeignKey(d => d.MaSan)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__DanhGia__MaSan__160F4887");
            });

            modelBuilder.Entity<DatSan>(entity =>
            {
               
                entity.HasKey(e => e.MaDatSan)
                    .HasName("PK__DatSan__747DC2D33BD8B45C");

                entity.ToTable("DatSan");

                entity.HasIndex(e => new { e.MaSan, e.NgayDat, e.TrangThai }, "IX_DatSan_San_Ngay");

                entity.Property(e => e.GhiChu).HasMaxLength(255);

                entity.Property(e => e.GiaSan).HasColumnType("decimal(12, 0)");

                entity.Property(e => e.NgayDat).HasColumnType("date");

                entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

                entity.Property(e => e.TienCoc).HasColumnType("decimal(12, 0)");

                entity.Property(e => e.TienGiam).HasColumnType("decimal(12, 0)");

                entity.Property(e => e.TongTien).HasColumnType("decimal(12, 0)");

                entity.Property(e => e.TrangThai)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .HasDefaultValueSql("('ChoThanhToan')");

                entity.HasOne(d => d.MaDatSanCoDinhNavigation)
                    .WithMany(p => p.DatSans)
                    .HasForeignKey(d => d.MaDatSanCoDinh)
                    .HasConstraintName("FK__DatSan__MaDatSan__76969D2E");

                entity.HasOne(d => d.MaNguoiDungNavigation)
                    .WithMany(p => p.DatSans)
                    .HasForeignKey(d => d.MaNguoiDung)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__DatSan__MaNguoiD__74AE54BC");

                entity.HasOne(d => d.MaSanNavigation)
                    .WithMany(p => p.DatSans)
                    .HasForeignKey(d => d.MaSan)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__DatSan__MaSan__75A278F5");

                entity.HasOne(d => d.MaVoucherNavigation)
                    .WithMany(p => p.DatSans)
                    .HasForeignKey(d => d.MaVoucher)
                    .HasConstraintName("FK__DatSan__MaVouche__778AC167");
            });

            modelBuilder.Entity<DatSanCoDinh>(entity =>
            {
                
                entity.HasKey(e => e.MaDatSanCoDinh)
                    .HasName("PK__DatSanCo__056C329B1AC0EFE0");

                entity.ToTable("DatSanCoDinh");

                entity.Property(e => e.CacThuTrongTuan)
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.Property(e => e.NgayBatDau).HasColumnType("date");

                entity.Property(e => e.NgayKetThuc).HasColumnType("date");

                entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

                entity.Property(e => e.TienCoc).HasColumnType("decimal(12, 0)");

                entity.Property(e => e.TongTien).HasColumnType("decimal(12, 0)");

                entity.Property(e => e.TrangThai)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .HasDefaultValueSql("('DangHoatDong')");

                entity.HasOne(d => d.MaNguoiDungNavigation)
                    .WithMany(p => p.DatSanCoDinhs)
                    .HasForeignKey(d => d.MaNguoiDung)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__DatSanCoD__MaNgu__6C190EBB");

                entity.HasOne(d => d.MaSanNavigation)
                    .WithMany(p => p.DatSanCoDinhs)
                    .HasForeignKey(d => d.MaSan)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__DatSanCoD__MaSan__6D0D32F4");
            });

            modelBuilder.Entity<DichVu>(entity =>
            {
                
                entity.HasKey(e => e.MaDichVu)
                    .HasName("PK__DichVu__C0E6DE8FE2969595");

                entity.ToTable("DichVu");

                entity.Property(e => e.DangKinhDoanh)
                    .IsRequired()
                    .HasDefaultValueSql("((1))");

                entity.Property(e => e.DonGia).HasColumnType("decimal(12, 0)");

                entity.Property(e => e.DonViTinh).HasMaxLength(30);

                entity.Property(e => e.TenDichVu).HasMaxLength(100);
            });

            modelBuilder.Entity<KhoiPhucMatKhau>(entity =>
            {
                entity.HasKey(e => e.MaKhoiPhuc)
                    .HasName("PK__KhoiPhuc__6BA082164350FDF4");

                entity.ToTable("KhoiPhucMatKhau");

                entity.Property(e => e.MaOtp)
                    .HasMaxLength(10)
                    .IsUnicode(false)
                    .HasColumnName("MaOTP");

                entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

                entity.HasOne(d => d.MaNguoiDungNavigation)
                    .WithMany(p => p.KhoiPhucMatKhaus)
                    .HasForeignKey(d => d.MaNguoiDung)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__KhoiPhucM__MaNgu__571DF1D5");
            });

            modelBuilder.Entity<MaGiamGia>(entity =>
            {
                entity.ToTable("MaGiamGia");
                entity.HasKey(e => e.MaVoucher)
                    .HasName("PK__MaGiamGi__0AAC5B11BFC8894D");

                entity.HasIndex(e => e.MaCode, "UQ__MaGiamGi__152C7C5C150AC50D")
                    .IsUnique();

                entity.Property(e => e.GiamToiDa).HasColumnType("decimal(12, 0)");

                entity.Property(e => e.GioiHanLuotDung).HasDefaultValueSql("((100))");

                entity.Property(e => e.MaCode)
                    .HasMaxLength(30)
                    .IsUnicode(false);
            });

            modelBuilder.Entity<NguoiDung>(entity =>
            {
                
                entity.HasKey(e => e.MaNguoiDung)
                    .HasName("PK__NguoiDun__C539D762A9A64B30");

                entity.ToTable("NguoiDung");

                entity.HasIndex(e => e.Email, "UX_NguoiDung_Email")
                    .IsUnique()
                    .HasFilter("([Email] IS NOT NULL)");

                entity.HasIndex(e => e.SoDienThoai, "UX_NguoiDung_SoDienThoai")
                    .IsUnique()
                    .HasFilter("([SoDienThoai] IS NOT NULL)");

                entity.Property(e => e.Email)
                       .HasMaxLength(100)
                       .IsUnicode(false)
                      .IsRequired(false);

                entity.Property(e => e.HoTen).HasMaxLength(100);

                entity.Property(e => e.MatKhau)
                    .HasMaxLength(255)
                    .IsUnicode(false)
                    .IsRequired(false);

                entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

                entity.Property(e => e.SoDienThoai)
                    .HasMaxLength(15)
                    .IsUnicode(false)
                    .IsRequired(false);

                entity.Property(e => e.TrangThaiHoatDong)
                    .IsRequired()
                    .HasDefaultValueSql("((1))");

                entity.Property(e => e.VaiTro)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .HasDefaultValueSql("('KhachHang')");
            });

            modelBuilder.Entity<SanBong>(entity =>
            {
               
                entity.HasKey(e => e.MaSan)
                    .HasName("PK__SanBong__3188C826D000B5FF");

                entity.ToTable("SanBong");

                entity.Property(e => e.HinhAnh)
                    .HasMaxLength(255)
                    .IsUnicode(false);

                entity.Property(e => e.MoTa).HasMaxLength(500);

                entity.Property(e => e.TenSan).HasMaxLength(100);

                entity.Property(e => e.TrangThai)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .HasDefaultValueSql("('HoatDong')");
            });

            modelBuilder.Entity<ThanhToan>(entity =>
            {
                entity.ToTable("ThanhToan");
                entity.HasKey(e => e.MaThanhToan)
                    .HasName("PK__ThanhToa__D4B25844EE307C34");

                entity.ToTable("ThanhToan");

                entity.HasIndex(e => new { e.MaDatSan, e.TrangThai }, "IX_ThanhToan_DatSan");

                entity.HasIndex(e => new { e.MaDatSanCoDinh, e.TrangThai }, "IX_ThanhToan_DatSanCoDinh");

                entity.HasIndex(e => e.MaGiaoDich, "UX_ThanhToan_MaGiaoDich")
                    .IsUnique()
                    .HasFilter("([MaGiaoDich] IS NOT NULL AND [TrangThai]<>'ThatBai')");

                entity.HasIndex(e => e.MaDatSan, "UX_ThanhToan_MotQRDangCho")
                    .IsUnique()
                    .HasFilter("([TrangThai]='ChoXuLy' AND [PhuongThuc]='VietQR' AND [LoaiThanhToan]<>'TienCoc')");

                entity.Property(e => e.LoaiThanhToan)
                    .HasMaxLength(30)
                    .IsUnicode(false);

                entity.Property(e => e.MaGiaoDich)
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.PhuongThuc)
                    .HasMaxLength(30)
                    .IsUnicode(false);

                entity.Property(e => e.SoTien).HasColumnType("decimal(12, 0)");

                entity.Property(e => e.ThoiGianThanhToan).HasDefaultValueSql("(getdate())");

                entity.Property(e => e.TrangThai)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .HasDefaultValueSql("('ThanhCong')");

                entity.HasOne(d => d.MaDatSanNavigation)
                    .WithOne(p => p.ThanhToan)
                    .HasForeignKey<ThanhToan>(d => d.MaDatSan)
                    .HasConstraintName("FK__ThanhToan__MaDat__09A971A2");

                entity.HasOne(d => d.MaDatSanCoDinhNavigation)
                    .WithMany(p => p.ThanhToans)
                    .HasForeignKey(d => d.MaDatSanCoDinh)
                    .HasConstraintName("FK__ThanhToan__MaDat__0A9D95DB");
            });

            modelBuilder.Entity<ThongBao>(entity =>
            {
                
                entity.HasKey(e => e.MaThongBao)
                    .HasName("PK__ThongBao__04DEB54E94B78471");

                entity.ToTable("ThongBao");

                entity.Property(e => e.DenNgay).HasColumnType("date");

                entity.Property(e => e.HienThi)
                    .IsRequired()
                    .HasDefaultValueSql("((1))");

                entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

                entity.Property(e => e.NoiDung).HasMaxLength(1000);

                entity.Property(e => e.TieuDe).HasMaxLength(150);

                entity.Property(e => e.TuNgay).HasColumnType("date");
            });

            modelBuilder.Entity<VwCongNoDatSan>(entity =>
            {
                entity.HasNoKey();

                entity.ToView("vw_CongNoDatSan");

                entity.Property(e => e.CanThu).HasColumnType("decimal(38, 0)");

                entity.Property(e => e.ConThieu).HasColumnType("decimal(38, 0)");

                entity.Property(e => e.DaThu).HasColumnType("decimal(38, 0)");

                entity.Property(e => e.DangChoQr)
                    .HasColumnType("decimal(38, 0)")
                    .HasColumnName("DangChoQR");

                entity.Property(e => e.HoTen).HasMaxLength(100);

                entity.Property(e => e.NgayDat).HasColumnType("date");

                entity.Property(e => e.SoDienThoai)
                    .HasMaxLength(15)
                    .IsUnicode(false);

                entity.Property(e => e.TenSan).HasMaxLength(100);

                entity.Property(e => e.TienDichVu).HasColumnType("decimal(38, 0)");

                entity.Property(e => e.TienSan).HasColumnType("decimal(12, 0)");

                entity.Property(e => e.TinhTrangThanhToan).HasMaxLength(20);

                entity.Property(e => e.TrangThaiDon)
                    .HasMaxLength(20)
                    .IsUnicode(false);
            });

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}
