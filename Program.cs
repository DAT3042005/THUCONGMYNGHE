using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.DuLieu;
using ThuCongMyNghe.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
{
    // Thông báo lỗi chuyển đổi dữ liệu (ví dụ nhập chữ vào ô số) bằng tiếng Việt.
    var m = options.ModelBindingMessageProvider;
    m.SetAttemptedValueIsInvalidAccessor(
        (value, field) => $"Giá trị “{value}” của {field} không hợp lệ."
    );
    m.SetMissingBindRequiredValueAccessor(field => $"Vui lòng nhập {field}.");
    m.SetMissingKeyOrValueAccessor(() => "Thiếu giá trị bắt buộc.");
    m.SetMissingRequestBodyRequiredValueAccessor(() => "Thiếu dữ liệu gửi lên.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Giá trị “{value}” không hợp lệ.");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị không hợp lệ.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Giá trị phải là số.");
    m.SetUnknownValueIsInvalidAccessor(field => $"Giá trị của {field} không hợp lệ.");
    m.SetValueIsInvalidAccessor(value => $"Giá trị “{value}” không hợp lệ.");
    m.SetValueMustBeANumberAccessor(field => $"{field} phải là số.");
    m.SetValueMustNotBeNullAccessor(field => $"Vui lòng nhập {field}.");
});

// Giữ nguyên ký tự tiếng Việt trong HTML thay vì mã hóa thành &#x...; (vẫn an toàn trước XSS).
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(options =>
    options.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(
        System.Text.Unicode.UnicodeRanges.All
    )
);
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"), sql =>
        sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
    )
);
builder
    .Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.User.RequireUniqueEmail = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<ThongBaoLoiTiengViet>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/TaiKhoan/DangNhap";
    options.AccessDeniedPath = "/TaiKhoan/KhongCoQuyen";
    options.Cookie.Name = ".MocViet.Auth";
    options.Cookie.HttpOnly = true;
    options.SlidingExpiration = true;
});
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".MocViet.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromHours(2);
});

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/TrangChu/Loi");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=CuaHang}/{action=Index}/{id?}");
await KhoiTaoDuLieu.InitializeAsync(app.Services, app.Configuration);
app.Run();

// Cho phép dự án kiểm thử (WebApplicationFactory) khởi động ứng dụng.
public partial class Program;
