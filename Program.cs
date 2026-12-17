using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------- Veritabanı (SQLite) ----------------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ---------------- Kimlik (Identity) + roller ----------------
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    // Ödevde istenen "sau" şifresine izin vermek için şifre kuralları gevşetildi
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
    .AddRoles<IdentityRole>()                 // rol desteği
    .AddUserManager<UyeUserManager>()         // yeni üyeye otomatik "Uye" rolü
    .AddEntityFrameworkStores<ApplicationDbContext>();

// ---------------- MCP: anahtar (Bearer) ile kimlik doğrulama ----------------
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulayici>(McpAnahtarDogrulayici.SemaAdi, null);

builder.Services.AddAuthorization(options =>
{
    // MCP ucu sadece geçerli MCP anahtarıyla kullanılabilir
    options.AddPolicy("McpPolitikasi", policy => policy
        .AddAuthenticationSchemes(McpAnahtarDogrulayici.SemaAdi)
        .RequireAuthenticatedUser());
});

// API isteklerinde login sayfasına yönlendirmek yerine 401 / 403 döndür
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// ---------------- İş kuralları servisleri (MVC, API ve MCP ortak) ----------------
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<AsiServisi>();
builder.Services.AddHttpContextAccessor();

// ---------------- REST API dokümantasyonu (Swagger) ----------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ---------------- MCP sunucusu ----------------
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)   // her istek bağımsız
    .WithTools<VetKlinikMcpAraclari>();                        // 3 araç

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Rolleri ve admin hesabını oluştur
using (var scope = app.Services.CreateScope())
{
    // 1) Veritabanını ve tabloları otomatik oluştur (bekleyen migration'ları uygula)
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();

    // 2) Rolleri ve Admin hesabını oluştur
    await RolVeAdminOlusturucu.OlusturAsync(scope.ServiceProvider);

    // 3) Veritabanı boşsa örnek verileri ekle
    await OrnekVeriOlusturucu.OlusturAsync(scope.ServiceProvider);
}
// ---------------- HTTP istek hattı ----------------
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();

    // Swagger: /swagger adresinde API test sayfası
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// MCP ucu: /mcp — sadece geçerli MCP anahtarıyla erişilebilir
app.MapMcp("/mcp").RequireAuthorization("McpPolitikasi");

app.Run();