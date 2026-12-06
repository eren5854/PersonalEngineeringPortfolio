using DotNetEnv;
using ED.GenericRepository;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.Context;
using PersonalEngineeringPortfolio.Extensions;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Options;
using Scrutor;

// .env dosyasını oku (yalnızca yerelde; dosya yoksa sessizce geçer)
Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Docker / internal proxy ağları için KnownNetworks ve KnownProxies temizlenir
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Configuration.AddEnvironmentVariables();

// ---------- CORS ----------
const string PortfolioCorsPolicy = "PortfolioCorsPolicy";

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?? ["https://erendelibas.com", "https://www.erendelibas.com"];

builder.Services.AddCors(options =>
{
    options.AddPolicy(PortfolioCorsPolicy, policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials(); // HttpOnly cookie / kimlik doğrulama kullanıldığı için
    });
});

// Kestrel: "Server: Kestrel" başlığını gizle, istek gövdesini sınırla
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 10 * 1024 * 1024; // 10 MB
});

// ---------- Veritabanı (PostgreSQL) ----------
var connectionString = builder.Configuration["DEFAULT_CONNECTION"]
    ?? throw new InvalidOperationException("DEFAULT_CONNECTION bulunamadı. .env dosyasını kontrol et (.env.example'a bak).");

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());

// ---------- Identity ----------
builder.Services
    .AddIdentityCore<AppUser>(options =>
    {
        // Güçlü şifre politikası
        options.Password.RequiredLength = 10;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = false; // e-posta onay akışı yok

        // Kaba kuvvet saldırılarına karşı hesap kilitleme
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddSignInManager()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// ---------- JWT (HttpOnly cookie'den okunur) ----------
builder.Services
    .AddOptions<JwtOption>()
    .Bind(builder.Configuration.GetSection(JwtOption.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer) && !string.IsNullOrWhiteSpace(o.Audience),
        "JWT__ISSUER ve JWT__AUDIENCE tanımlı olmalı.")
    .Validate(o => System.Text.Encoding.UTF8.GetByteCount(o.SecretKey) >= 64,
        "JWT__SECRETKEY en az 64 byte olmalı (HMAC-SHA512).")
    .ValidateOnStart();

builder.Services.AddJwtCookieAuthentication();   // Extensions/AuthenticationExtensions.cs

// ---------- Güvenlik: CSRF, rate limit ----------
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "portfolio_af";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    // HTTPS isteklerinde (proxy arkasında X-Forwarded-Proto ile de) Secure olur; düz HTTP'de hata fırlatmaz
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddPortfolioRateLimiting();      // Extensions/SecurityExtensions.cs

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 6 * 1024 * 1024; // görsel yüklemeleri için üst sınır
    options.ValueCountLimit = 200;
});

// ---------- Service ve Repository kayıtları ----------
// IAuthService -> AuthService, IProjectRepository -> ProjectRepository,
// ayrıca IRepository<Project> -> ProjectRepository gibi eşleşmeleri otomatik ekler.
builder.Services.Scan(scan => scan
    .FromAssemblies(typeof(Program).Assembly)
    .AddClasses(classes => classes
        .InNamespaces(
            "PersonalEngineeringPortfolio.Services",
            "PersonalEngineeringPortfolio.Repositories")
        .Where(t => !t.IsNested), publicOnly: false)
    .UsingRegistrationStrategy(RegistrationStrategy.Skip)
    // Yalnızca projenin kendi arayüzleri + ED.GenericRepository (IDisposable, IEquatable vb. hariç)
    .AsImplementedInterfaces(i => i.Namespace is not null && !i.Namespace.StartsWith("System"))
    .WithScopedLifetime());

builder.Services.AddMemoryCache();

// Razor çıktısında Türkçe karakterler (ı, ş, ğ...) entity'ye çevrilmesin; HTML özel karakterleri yine encode edilir
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(options =>
    options.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllersWithViews(options =>
{
    // Tüm POST/PUT/DELETE isteklerinde CSRF token zorunlu
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    TurkishValidationMessages.Apply(options);
});

if (!builder.Environment.IsDevelopment())
{
    builder.Services.AddHsts(options =>
    {
        options.MaxAge = TimeSpan.FromDays(365);
        options.IncludeSubDomains = true;
    });
}

var app = builder.Build();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Veritabanı migration + ilk admin + varsayılan içerik
await DatabaseInitializer.InitializeAsync(app);

app.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}");
app.UseSecurityHeaders();                         // Extensions/SecurityExtensions.cs
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseCors(PortfolioCorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Admin paneli: /admin-panel/{controller}/{action}/{id}
app.MapAreaControllerRoute(
    name: "admin",
    areaName: "Admin",
    pattern: "admin-panel/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
