using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Rewrite; 

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllersWithViews();

// Cấu hình Session (Dùng cho Giỏ hàng)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Cấu hình Authentication cho Shop
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(option =>
                {
                    option.Cookie.Name = "TaiNguyenShop.Customer";
                    option.LoginPath = "/Account/Login";
                    option.AccessDeniedPath = "/Account/AccessDenied";
                    option.ExpireTimeSpan = TimeSpan.FromDays(7);
                });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

var options = new RewriteOptions()
    .AddRewrite(@"^images/products/(?!nophoto\.png).*$", "images/products/nophoto.png", skipRemainingRules: true);
app.UseRewriter(options);

app.UseStaticFiles(); 
app.UseRouting();

// Sử dụng Session
app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Lấy chuỗi kết nối từ appsettings.json và khởi tạo tầng Business
string connectionString = builder.Configuration.GetConnectionString("LiteCommerceDB")
    ?? throw new InvalidOperationException("Không tìm thấy chuỗi kết nối 'LiteCommerceDB'.");

SV23T1020463.BusinessLayers.Configuration.Initialize(connectionString);

app.Run();