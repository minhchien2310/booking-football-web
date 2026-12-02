using Microsoft.AspNetCore.HttpOverrides;
using DatSanBanh.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=localhost;Database=QuanLyDatSanBanh;Trusted_Connection=True;TrustServerCertificate=True;";

builder.Services.AddDbContext<QuanLyDatSanBanhContext>(options =>
    options.UseSqlServer(connectionString));


// 1. Đăng ký dịch vụ lưu cache và Session (giống Bài 6 giáo trình STU)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(cfg =>
{
    cfg.Cookie.Name = "QuanLyDatSanBanh";
    cfg.IdleTimeout = new TimeSpan(0, 60, 0); // Tồn tại 60 phút
});
builder.Services.AddAuthentication()
    .AddCookie("External", o => o.ExpireTimeSpan = TimeSpan.FromMinutes(10))
    .AddGoogle("Google", o =>
    {
        o.SignInScheme = "External";
        o.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
        o.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
        o.AccessDeniedPath = "/TaiKhoan/DangNhap";
        o.ClaimActions.MapJsonKey("email_verified", "email_verified");

        // Luôn bật màn hình chọn tài khoản Google
        o.Events.OnRedirectToAuthorizationEndpoint = context =>
        {
            var separator = context.RedirectUri.Contains('?') ? "&" : "?";
            context.Response.Redirect(context.RedirectUri + separator + "prompt=select_account");
            return Task.CompletedTask;
        };
    })
    .AddFacebook("Facebook", o =>
    {
        o.SignInScheme = "External";
        o.AppId = builder.Configuration["Authentication:Facebook:AppId"]!;
        o.AppSecret = builder.Configuration["Authentication:Facebook:AppSecret"]!;
        o.AccessDeniedPath = "/TaiKhoan/DangNhap";
        o.Scope.Add("email");
        o.Fields.Add("email");
    });
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
var app = builder.Build();
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// 2. Kích hoạt Session (bắt buộc đặt trước MapControllerRoute)
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();