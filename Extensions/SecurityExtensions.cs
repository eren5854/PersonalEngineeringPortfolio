using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace PersonalEngineeringPortfolio.Extensions;

public static class RateLimitPolicies
{
    public const string Login = "login";
    public const string Contact = "contact";
}

public static class SecurityExtensions
{
    /// <summary>
    /// IP başına istek sınırları: genel trafik, login denemeleri ve iletişim formu için ayrı politikalar.
    /// </summary>
    public static IServiceCollection AddPortfolioRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Tüm site: IP başına dakikada 200 istek
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(ClientIp(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 200,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

            // Login: IP başına 5 dakikada 10 deneme (Identity lockout'a ek katman)
            options.AddPolicy(RateLimitPolicies.Login, context =>
                RateLimitPartition.GetFixedWindowLimiter(ClientIp(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(5),
                    QueueLimit = 0
                }));

            // İletişim formu: IP başına 10 dakikada 3 mesaj (spam koruması)
            options.AddPolicy(RateLimitPolicies.Contact, context =>
                RateLimitPartition.GetFixedWindowLimiter(ClientIp(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 3,
                    Window = TimeSpan.FromMinutes(10),
                    QueueLimit = 0
                }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();

                await context.HttpContext.Response.WriteAsJsonAsync(
                    new { message = "Çok fazla istek gönderdiniz. Lütfen biraz bekleyip tekrar deneyin." },
                    cancellationToken);
            };
        });

        return services;
    }

    /// <summary>
    /// Tarayıcı güvenlik başlıkları: CSP, clickjacking, MIME sniffing, referrer ve izin politikaları.
    /// </summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        var env = app.ApplicationServices.GetRequiredService<IWebHostEnvironment>();

        // Geliştirmede Visual Studio / dotnet watch tarayıcı yenileme bağlantısına izin ver
        string connectSrc = env.IsDevelopment() ? "'self' ws: wss: http://localhost:* https://localhost:*" : "'self'";

        string csp = string.Join("; ",
            "default-src 'self'",
            "script-src 'self'",
            "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com",
            "font-src 'self' https://fonts.gstatic.com",
            "img-src 'self' data:",
            $"connect-src {connectSrc}",
            "object-src 'none'",
            "base-uri 'self'",
            "form-action 'self'",
            "frame-ancestors 'none'");

        return app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = csp;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["Cross-Origin-Resource-Policy"] = "same-origin";

            // Admin ve login sayfaları arama motorlarında görünmesin, önbelleğe alınmasın
            var path = context.Request.Path;
            if (path.StartsWithSegments("/admin-panel") || path.StartsWithSegments("/login"))
            {
                headers["X-Robots-Tag"] = "noindex, nofollow";
                headers.CacheControl = "no-store, no-cache, must-revalidate";
                headers.Pragma = "no-cache";
            }

            await next();
        });
    }

    private static string ClientIp(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
