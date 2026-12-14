using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using VetKlinik.Data;
using VetKlinik.Extensions;
using VetKlinik.Models;
using VetKlinik.Services;

// --- Kültür: Türkçe tarih ve gün adları, ama ondalık ayırıcı nokta ---
var kultur = new CultureInfo("tr-TR");
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = "";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
kultur.NumberFormat.CurrencyGroupSeparator = "";
CultureInfo.DefaultThreadCurrentCulture = kultur;
CultureInfo.DefaultThreadCurrentUICulture = kultur;

var builder = WebApplication.CreateBuilder(args);

// --- Veritabanı ---
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- Identity: kullanıcılar ve roller ---
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 3; // ödev admin şifresi "sau"
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<TurkceIdentityHatalari>() // kayıt hatalarını Türkçe göster
    .AddDefaultTokenProviders();

// --- Çerez ayarları (tarayıcı oturumu) ---
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// --- JWT: MCP istemcileri ve API için token doğrulama ---
var jwtAnahtari = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtAnahtari) || jwtAnahtari.Length < 32)
{
    // Anahtar yoksa (örneğin projeyi ilk kez klonlayan hoca) uygulama yine de çalışsın diye geçici anahtar üret.
    // Bu durumda uygulama her yeniden başladığında eski token'lar geçersiz olur.
    jwtAnahtari = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    builder.Configuration["Jwt:Key"] = jwtAnahtari;
    Console.WriteLine("UYARI: Jwt:Key bulunamadı, geçici anahtar üretildi.");
}

builder.Services.AddAuthentication() // varsayılan şema Identity çerezi olarak kalır
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtAnahtari)),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    });

// MCP ucuna sadece geçerli token ile girilebilsin
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("McpPolitikasi", policy => policy
        .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser());

// --- MVC ---
builder.Services.AddControllersWithViews(options =>
    {
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
    });

// --- Servis katmanı (iş kuralları tek yerde; MVC, API ve MCP bunları kullanır) ---
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IAsiService, AsiService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IRaporService, RaporService>();
builder.Services.AddScoped<ITokenService, TokenService>();

// --- MCP sunucusu: [McpServerToolType] sınıflarındaki araçları otomatik bulur ---
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // sonradan yüklenen dosyalar (wwwroot/uploads) için; MapStaticAssets sadece derleme anındaki dosyaları sunar
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP ucu: /mcp (Streamable HTTP), sadece token ile
app.MapMcp("/mcp").RequireAuthorization("McpPolitikasi");

app.Run();